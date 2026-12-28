program Messaging;
{ System.Messaging (TO-DO-PAS "Native Pascal: System.Diagnostics, System.Messaging and System.Masks"): listeners, methods
  and anonymous methods, subscribed to message classes, numbered from 1, called in their order with the sender and the
  message, only for their class (not its descendants); unsubscribed by number, by method and by anonymous method, and
  while a message is sent (the rest of that sending then leaves them out, at once or at its end); one subscribed while a
  message is sent hearing the next one; SendMessage freeing the message, or not, and freeing it where a listener raises;
  TObjectMessage freeing its object where it owns it; DefaultManager made once; a manager of the program's own. The
  generic messages are named through aliases here, and directly in GenericClassReferences. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Messaging;

type
  TStringMessage = TMessage<string>;
  TIntegerMessage = TMessage<Integer>;

  TLoudMessage = class(TStringMessage)
  end;

  TNoted = class(TMessage)
  public
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TThing = class
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TThingMessage = TObjectMessage<TThing>;

  TListener = class
    Name: string;
    Manager: TMessageManager;
    Victim: Integer;
    Immediate: Boolean;
    constructor Create(const AName: string);
    procedure Hear(const Sender: TObject; const M: TMessage);
    procedure HearAndDrop(const Sender: TObject; const M: TMessage);
    procedure HearAndRaise(const Sender: TObject; const M: TMessage);
  end;

var
  Log: string;

procedure Note(const Text: string);
begin
  Log := Log + Text + ' ';
end;

procedure Flush(const Title: string);
begin
  if Log = '' then
    WriteLn(Title, ': none')
  else
    WriteLn(Title, ': ', Trim(Log));
  Log := '';
end;

function Describe(const Sender: TObject; const M: TMessage): string;
begin
  if Sender = nil then
    Result := 'nil'
  else
    Result := Sender.ClassName;
  if M is TStringMessage then
    Result := Result + '/' + TStringMessage(M).Value
  else if M is TIntegerMessage then
    Result := Result + '/' + IntToStr(TIntegerMessage(M).Value)
  else if M is TNoted then
    Result := Result + '/' + TNoted(M).Name
  else if M is TThingMessage then
    Result := Result + '/' + TThingMessage(M).Value.Name;
end;

constructor TNoted.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNoted.Destroy;
begin
  Note('freed:' + Name);
  inherited Destroy;
end;

constructor TThing.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TThing.Destroy;
begin
  Note('thing-freed:' + Name);
  inherited Destroy;
end;

constructor TListener.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

procedure TListener.Hear(const Sender: TObject; const M: TMessage);
begin
  Note(Name + '<' + Describe(Sender, M));
end;

procedure TListener.HearAndDrop(const Sender: TObject; const M: TMessage);
begin
  Note(Name + '<' + Describe(Sender, M));
  Manager.Unsubscribe(TStringMessage, Victim, Immediate);
end;

procedure TListener.HearAndRaise(const Sender: TObject; const M: TMessage);
begin
  Note(Name + '<' + Describe(Sender, M));
  raise Exception.Create('listener failed');
end;

var
  Manager: TMessageManager;
  A, B, C: TListener;
  Anonymous, Other: TMessageListener;
  IdA, IdB, IdAnonymous, IdInteger, IdLate, IdNoted: Integer;
  Kept: TStringMessage;
  Unsent: TNoted;
  Thing: TThing;

begin
  Manager := TMessageManager.Create;
  A := TListener.Create('A');
  B := TListener.Create('B');
  C := TListener.Create('C');
  Anonymous := procedure(const Sender: TObject; const M: TMessage)
    begin
      Note('anon<' + Describe(Sender, M));
    end;

  Other := procedure(const Sender: TObject; const M: TMessage)
    begin
      Note('other<' + Describe(Sender, M));
    end;
  Manager.SubscribeToMessage(TIntegerMessage, Other);
  IdA := Manager.SubscribeToMessage(TStringMessage, A.Hear);
  Manager.SubscribeToMessage(TStringMessage, Other);
  IdAnonymous := Manager.SubscribeToMessage(TStringMessage, Anonymous);
  IdB := Manager.SubscribeToMessage(TStringMessage, B.Hear);
  IdInteger := Manager.SubscribeToMessage(TIntegerMessage, C.Hear);
  WriteLn(IdA, ' ', IdAnonymous, ' ', IdB, ' ', IdInteger);
  Manager.SendMessage(A, TStringMessage.Create('one'));
  Flush('string');
  Manager.SendMessage(nil, TIntegerMessage.Create(42));
  Flush('integer');
  Manager.SendMessage(B, TLoudMessage.Create('loud'));
  Flush('descendant');

  Manager.Unsubscribe(TStringMessage, IdA);
  Manager.SendMessage(nil, TStringMessage.Create('two'));
  Flush('without A');
  Manager.Unsubscribe(TStringMessage, B.Hear);
  Manager.SendMessage(nil, TStringMessage.Create('three'));
  Flush('without B');
  Manager.Unsubscribe(TStringMessage, Anonymous);
  Manager.SendMessage(nil, TStringMessage.Create('four'));
  Flush('without anon');
  Manager.Unsubscribe(TStringMessage, Other);
  Manager.SendMessage(nil, TStringMessage.Create('none'));
  Flush('without other');
  Manager.Unsubscribe(TStringMessage, 999);
  Manager.Unsubscribe(TIntegerMessage, A.Hear);
  Manager.SendMessage(nil, TIntegerMessage.Create(7));
  Flush('unknown ones');

  A.Manager := Manager;
  IdA := Manager.SubscribeToMessage(TStringMessage, A.HearAndDrop);
  IdB := Manager.SubscribeToMessage(TStringMessage, B.Hear);
  A.Victim := IdB;
  A.Immediate := False;
  Manager.SendMessage(nil, TStringMessage.Create('five'));
  Manager.SendMessage(nil, TStringMessage.Create('six'));
  Flush('dropped later');
  IdB := Manager.SubscribeToMessage(TStringMessage, B.Hear);
  A.Victim := IdB;
  A.Immediate := True;
  Manager.SendMessage(nil, TStringMessage.Create('seven'));
  Manager.SendMessage(nil, TStringMessage.Create('eight'));
  Flush('dropped at once');
  A.Victim := IdA;
  Manager.SendMessage(nil, TStringMessage.Create('nine'));
  Manager.SendMessage(nil, TStringMessage.Create('ten'));
  Flush('itself');

  IdLate := 0;
  Anonymous := procedure(const Sender: TObject; const M: TMessage)
    begin
      Note('first<' + Describe(Sender, M));
      if IdLate = 0 then
        IdLate := Manager.SubscribeToMessage(TStringMessage, C.Hear);
    end;
  Manager.SubscribeToMessage(TStringMessage, Anonymous);
  Manager.SendMessage(nil, TStringMessage.Create('eleven'));
  Manager.SendMessage(nil, TStringMessage.Create('twelve'));
  Flush('subscribed while sent');
  WriteLn(IdLate);

  IdNoted := Manager.SubscribeToMessage(TNoted, A.Hear);
  Manager.SendMessage(nil, TNoted.Create('n1'));
  Flush('disposed');
  Kept := TStringMessage.Create('kept');
  Unsent := TNoted.Create('n2');
  Manager.SendMessage(nil, Unsent, False);
  Manager.SendMessage(nil, Kept, False);
  Flush('not disposed');
  WriteLn(Kept.Value);
  Kept.Free;
  Unsent.Free;
  Flush('freed by the program');
  Manager.Unsubscribe(TNoted, IdNoted);
  Manager.SubscribeToMessage(TNoted, C.HearAndRaise);
  try
    Manager.SendMessage(C, TNoted.Create('n3'));
  except
    on E: Exception do
      Note(E.Message);
  end;
  Flush('raised');
  Manager.SendMessage(nil, TStringMessage.Create('after'));
  Flush('after the raise');

  Manager.SubscribeToMessage(TThingMessage, B.Hear);
  Manager.SendMessage(nil, TThingMessage.Create(TThing.Create('owned')));
  Flush('owned');
  Thing := TThing.Create('lent');
  Manager.SendMessage(nil, TThingMessage.Create(Thing, False));
  Flush('lent');
  Thing.Free;
  Flush('freed by the program');

  WriteLn(TMessageManager.DefaultManager = TMessageManager.DefaultManager, ' ', TMessageManager.DefaultManager <> Manager);
  TMessageManager.DefaultManager.SubscribeToMessage(TStringMessage, A.Hear);
  TMessageManager.DefaultManager.SendMessage(nil, TStringMessage.Create('default'));
  Flush('default');

  Manager.Free;
  A.Free;
  B.Free;
  C.Free;
end.

(* Output:
2 4 5 6
string: A<TListener/one other<TListener/one anon<TListener/one B<TListener/one
integer: other<nil/42 C<nil/42
descendant: none
without A: other<nil/two anon<nil/two B<nil/two
without B: other<nil/three anon<nil/three
without anon: other<nil/four
without other: none
unknown ones: other<nil/7 C<nil/7
dropped later: A<nil/five A<nil/six
dropped at once: A<nil/seven A<nil/eight
itself: A<nil/nine
subscribed while sent: first<nil/eleven first<nil/twelve C<nil/twelve
11
disposed: A<nil/n1 freed:n1
not disposed: A<nil/n2 first<nil/kept C<nil/kept
kept
freed by the program: freed:n2
raised: C<TListener/n3 freed:n3 listener failed
after the raise: first<nil/after C<nil/after
owned: B<nil/owned thing-freed:owned
lent: B<nil/lent
freed by the program: thing-freed:lent
TRUE TRUE
default: A<nil/default
*)
