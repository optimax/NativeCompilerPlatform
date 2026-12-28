unit System.Messaging;

{ Delphi's System.Messaging (TO-DO-PAS "Native Pascal: System.Diagnostics, System.Messaging and System.Masks"): messages
  (TMessage, TMessage<T> of a value, TObjectMessage<T> of an object it may own) and TMessageManager, which sends a
  message to the listeners subscribed to its class, methods and anonymous methods alike, in the order they subscribed.
  Each subscription has its number, from 1 up, by which it is unsubscribed, or by its listener. A listener
  unsubscribed while a message is sent is not called any more; it leaves the list at once, or, where Immediate is
  False, when no message is being sent. A listener subscribed while a message is sent first hears the next.
  SendMessage frees the message after it, unless ADispose is False. DefaultManager is made on its first use and freed
  at the program's end. Written for Native Pascal: nothing in it is copied from Delphi's run-time library. }

interface

uses
  System.SysUtils, System.Generics.Collections;

type
  TMessageBase = class abstract
  end;

  TMessage = TMessageBase;

  TMessage<T> = class(TMessage)
  protected
    FValue: T;
  public
    constructor Create(const AValue: T);
    property Value: T read FValue;
  end;

  TObjectMessage<T: class> = class(TMessage<T>)
  protected
    FOwnsObject: Boolean;
  public
    constructor Create(const AValue: T; AOwnsObject: Boolean = True);
    destructor Destroy; override;
    property OwnsObject: Boolean read FOwnsObject write FOwnsObject;
  end;

  TMessageListener = reference to procedure(const Sender: TObject; const M: TMessage);
  TMessageListenerMethod = procedure(const Sender: TObject; const M: TMessage) of object;

  TMessageManager = class
  public
    type
      TSubscription = class
      public
        Id: Integer;
        Listener: TMessageListener;
        ListenerMethod: TMessageListenerMethod;
        Removed: Boolean;
      end;
  private
    FLists: TObjectDictionary<TClass, TObjectList<TSubscription>>;
    FRetired: TObjectList<TSubscription>;
    FLastId: Integer;
    FSending: Integer;
    FPending: Boolean;
    function ListOf(const AMessageClass: TClass; Make: Boolean): TObjectList<TSubscription>;
    function Subscribe(const AMessageClass: TClass; Subscription: TSubscription): Integer;
    procedure Remove(List: TObjectList<TSubscription>; Index: Integer; Immediate: Boolean);
    procedure Purge;
    class var FDefaultManager: TMessageManager;
    class function GetDefaultManager: TMessageManager; static;
  public
    constructor Create;
    destructor Destroy; override;
    function SubscribeToMessage(const AMessageClass: TClass; const AListener: TMessageListener): Integer; overload;
    function SubscribeToMessage(const AMessageClass: TClass; const AListenerMethod: TMessageListenerMethod): Integer; overload;
    procedure Unsubscribe(const AMessageClass: TClass; Id: Integer; Immediate: Boolean = False); overload;
    procedure Unsubscribe(const AMessageClass: TClass; const AListener: TMessageListener; Immediate: Boolean = False); overload;
    procedure Unsubscribe(const AMessageClass: TClass; const AListenerMethod: TMessageListenerMethod; Immediate: Boolean = False); overload;
    procedure SendMessage(const Sender: TObject; AMessage: TMessage); overload;
    procedure SendMessage(const Sender: TObject; AMessage: TMessage; ADispose: Boolean); overload;
    class property DefaultManager: TMessageManager read GetDefaultManager;
  end;

implementation

constructor TMessage<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
end;

constructor TObjectMessage<T>.Create(const AValue: T; AOwnsObject: Boolean);
begin
  inherited Create(AValue);
  FOwnsObject := AOwnsObject;
end;

destructor TObjectMessage<T>.Destroy;
begin
  if FOwnsObject then
    FValue.Free;
  inherited Destroy;
end;

constructor TMessageManager.Create;
begin
  inherited Create;
  FLists := TObjectDictionary<TClass, TObjectList<TSubscription>>.Create([doOwnsValues]);
  FRetired := TObjectList<TSubscription>.Create(True);
end;

destructor TMessageManager.Destroy;
begin
  FRetired.Free;
  FLists.Free;
  inherited Destroy;
end;

class function TMessageManager.GetDefaultManager: TMessageManager;
begin
  if FDefaultManager = nil then
    FDefaultManager := TMessageManager.Create;
  Result := FDefaultManager;
end;

{ The subscriptions to a message class, made where Make. }
function TMessageManager.ListOf(const AMessageClass: TClass; Make: Boolean): TObjectList<TSubscription>;
begin
  if not FLists.TryGetValue(AMessageClass, Result) then
  begin
    Result := nil;
    if Make then
    begin
      Result := TObjectList<TSubscription>.Create(True);
      FLists.Add(AMessageClass, Result);
    end;
  end;
end;

function TMessageManager.Subscribe(const AMessageClass: TClass; Subscription: TSubscription): Integer;
begin
  Inc(FLastId);
  Subscription.Id := FLastId;
  ListOf(AMessageClass, True).Add(Subscription);
  Result := FLastId;
end;

function TMessageManager.SubscribeToMessage(const AMessageClass: TClass; const AListener: TMessageListener): Integer;
var
  Subscription: TSubscription;
begin
  Subscription := TSubscription.Create;
  Subscription.Listener := AListener;
  Result := Subscribe(AMessageClass, Subscription);
end;

function TMessageManager.SubscribeToMessage(const AMessageClass: TClass; const AListenerMethod: TMessageListenerMethod): Integer;
var
  Subscription: TSubscription;
begin
  Subscription := TSubscription.Create;
  Subscription.ListenerMethod := AListenerMethod;
  Result := Subscribe(AMessageClass, Subscription);
end;

{ A subscription not called any more: out of its list now where Immediate or no message is being sent, else when the
  sending ends; one taken out while a message is being sent is freed when the sending ends, since it may still be on
  the sending's list. }
procedure TMessageManager.Remove(List: TObjectList<TSubscription>; Index: Integer; Immediate: Boolean);
var
  Subscription: TSubscription;
begin
  Subscription := List[Index];
  Subscription.Removed := True;
  if FSending = 0 then
    List.Delete(Index)
  else if Immediate then
    FRetired.Add(List.Extract(Subscription))
  else
    FPending := True;
end;

procedure TMessageManager.Unsubscribe(const AMessageClass: TClass; Id: Integer; Immediate: Boolean);
var
  List: TObjectList<TSubscription>;
  I: Integer;
begin
  List := ListOf(AMessageClass, False);
  if List = nil then
    Exit;
  for I := 0 to List.Count - 1 do
    if (List[I].Id = Id) and not List[I].Removed then
    begin
      Remove(List, I, Immediate);
      Exit;
    end;
end;

procedure TMessageManager.Unsubscribe(const AMessageClass: TClass; const AListener: TMessageListener; Immediate: Boolean);
var
  List: TObjectList<TSubscription>;
  I: Integer;
begin
  List := ListOf(AMessageClass, False);
  if List = nil then
    Exit;
  { The listeners compared by the references their variables hold, read through the variables' addresses, as a reference
    to a routine's @ is its variable's address; without @ Delphi would call them. }
  for I := 0 to List.Count - 1 do
    if Assigned(List[I].Listener) and (PPointer(@List[I].Listener)^ = PPointer(@AListener)^) and not List[I].Removed then
    begin
      Remove(List, I, Immediate);
      Exit;
    end;
end;

procedure TMessageManager.Unsubscribe(const AMessageClass: TClass; const AListenerMethod: TMessageListenerMethod; Immediate: Boolean);
var
  List: TObjectList<TSubscription>;
  I: Integer;
  Method: TMessageListenerMethod;
begin
  List := ListOf(AMessageClass, False);
  if List = nil then
    Exit;
  for I := 0 to List.Count - 1 do
  begin
    Method := List[I].ListenerMethod;
    if Assigned(Method) and (TMethod(Method) = TMethod(AListenerMethod)) and not List[I].Removed then
    begin
      Remove(List, I, Immediate);
      Exit;
    end;
  end;
end;

{ The subscriptions marked removed while messages were sent, out of their lists. }
procedure TMessageManager.Purge;
var
  List: TObjectList<TSubscription>;
  I: Integer;
begin
  FPending := False;
  for List in FLists.Values do
    for I := List.Count - 1 downto 0 do
      if List[I].Removed then
        List.Delete(I);
end;

procedure TMessageManager.SendMessage(const Sender: TObject; AMessage: TMessage);
begin
  SendMessage(Sender, AMessage, True);
end;

{ The message to each listener subscribed to its class when it is sent, in their order, those unsubscribed meanwhile
  left out; freed after where ADispose, even where a listener raises. }
procedure TMessageManager.SendMessage(const Sender: TObject; AMessage: TMessage; ADispose: Boolean);
var
  List: TObjectList<TSubscription>;
  Subscriptions: TArray<TSubscription>;
  Subscription: TSubscription;
  I: Integer;
begin
  try
    if AMessage = nil then
      Exit;
    List := ListOf(AMessage.ClassType, False);
    if (List = nil) or (List.Count = 0) then
      Exit;
    Subscriptions := List.ToArray;
    Inc(FSending);
    try
      for I := 0 to High(Subscriptions) do
      begin
        Subscription := Subscriptions[I];
        if Subscription.Removed then
          Continue;
        if Assigned(Subscription.Listener) then
          Subscription.Listener(Sender, AMessage)
        else
          Subscription.ListenerMethod(Sender, AMessage);
      end;
    finally
      Dec(FSending);
      if FSending = 0 then
      begin
        if FPending then
          Purge;
        FRetired.Clear;
      end;
    end;
  finally
    if ADispose then
      AMessage.Free;
  end;
end;

initialization

finalization
  TMessageManager.FDefaultManager.Free;
end.
