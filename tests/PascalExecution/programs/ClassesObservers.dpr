program ClassesObservers;

{ System.Classes' observers (TO-DO-PAS "System.Classes for the VCL: Observers"): a component that allows an edit link,
  a position's observers, a value's and a kind of its own (TObserverMapping.GetObserverID) has them added (ObserverAdded),
  is told of a control's change and a list's selection through TLinkObservers, its observers made inactive and taken
  away; the errors of a second edit link that edits, a kind the component does not allow, an object that is no observer
  and an ID without observers; a read-only edit link beside one that edits; TInterfaceList's items, indexes, errors and
  for-in; each observer freed when the last reference to it goes. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes;

type
  TObserverBase = class(TInterfacedObject, IObserver)
  private
    FName: string;
    FActive: Boolean;
    FToggle: TObserverToggleEvent;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    procedure Removed;
    function GetActive: Boolean;
    procedure SetActive(Value: Boolean);
    function GetOnObserverToggle: TObserverToggleEvent;
    procedure SetOnObserverToggle(AEvent: TObserverToggleEvent);
  end;

  TEditLink = class(TObserverBase, ISingleCastObserver, IEditLinkObserver, IObserverTrack)
  private
    FReadOnly: Boolean;
    FEditing: Boolean;
    FModified: Boolean;
    FUpdating: Integer;
  public
    procedure Update;
    function Edit: Boolean;
    procedure Reset;
    procedure Modified;
    function IsModified: Boolean;
    function IsValidChar(AKey: Char): Boolean;
    function IsRequired: Boolean;
    function GetIsReadOnly: Boolean;
    procedure SetIsReadOnly(Value: Boolean);
    function GetIsEditing: Boolean;
    procedure BeginUpdate;
    procedure EndUpdate;
    function GetUpdating: Boolean;
    function GetFormatLink: IEditFormatLink;
    function GetTrack: Boolean;
  end;

  TPositionLink = class(TObserverBase, IMultiCastObserver, IPositionLinkObserver170, IPositionLinkObserver)
  public
    procedure PosChanged;
    procedure PosChanging;
  end;

  TOldPositionLink = class(TObserverBase, IMultiCastObserver, IPositionLinkObserver170)
  public
    procedure PosChanged;
  end;

  TValueLink = class(TObserverBase, IMultiCastObserver, IControlValueObserver)
  public
    procedure ValueModified;
    procedure ValueUpdate;
  end;

  TWatched = class(TComponent)
  protected
    function CanObserve(const ID: Integer): Boolean; override;
    procedure ObserverAdded(const ID: Integer; const Observer: IObserver); override;
  end;

  INamed = interface
    ['{6F1C2A55-0B7E-4D8A-9C3B-2E5F7A1D4C90}']
    function GetName: string;
  end;

  TItem = class(TInterfacedObject, INamed)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    function GetName: string;
  end;

var
  CustomID: Integer;

constructor TObserverBase.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  FActive := True;
end;

destructor TObserverBase.Destroy;
begin
  Writeln('freed ', FName);
  inherited Destroy;
end;

procedure TObserverBase.Removed;
begin
  Writeln(FName, ' removed');
end;

function TObserverBase.GetActive: Boolean;
begin
  Result := FActive;
end;

procedure TObserverBase.SetActive(Value: Boolean);
begin
  FActive := Value;
  if Assigned(FToggle) then
    FToggle(Self, Value);
end;

function TObserverBase.GetOnObserverToggle: TObserverToggleEvent;
begin
  Result := FToggle;
end;

procedure TObserverBase.SetOnObserverToggle(AEvent: TObserverToggleEvent);
begin
  FToggle := AEvent;
end;

procedure TEditLink.Update;
begin
  Writeln(FName, ' update');
end;

function TEditLink.Edit: Boolean;
begin
  Writeln(FName, ' edit');
  FEditing := True;
  Result := not FReadOnly;
end;

procedure TEditLink.Reset;
begin
  Writeln(FName, ' reset');
  FEditing := False;
  FModified := False;
end;

procedure TEditLink.Modified;
begin
  Writeln(FName, ' modified');
  FModified := True;
end;

function TEditLink.IsModified: Boolean;
begin
  Result := FModified;
end;

function TEditLink.IsValidChar(AKey: Char): Boolean;
begin
  Result := CharInSet(AKey, ['0'..'9']);
end;

function TEditLink.IsRequired: Boolean;
begin
  Result := False;
end;

function TEditLink.GetIsReadOnly: Boolean;
begin
  Result := FReadOnly;
end;

procedure TEditLink.SetIsReadOnly(Value: Boolean);
begin
  FReadOnly := Value;
end;

function TEditLink.GetIsEditing: Boolean;
begin
  Result := FEditing;
end;

procedure TEditLink.BeginUpdate;
begin
  Inc(FUpdating);
end;

procedure TEditLink.EndUpdate;
begin
  Dec(FUpdating);
end;

function TEditLink.GetUpdating: Boolean;
begin
  Result := FUpdating > 0;
end;

function TEditLink.GetFormatLink: IEditFormatLink;
begin
  Result := nil;
end;

function TEditLink.GetTrack: Boolean;
begin
  Result := True;
end;

procedure TPositionLink.PosChanged;
begin
  Writeln(FName, ' position changed');
end;

procedure TPositionLink.PosChanging;
begin
  Writeln(FName, ' position changing');
end;

procedure TOldPositionLink.PosChanged;
begin
  Writeln(FName, ' position changed (170)');
end;

procedure TValueLink.ValueModified;
begin
  Writeln(FName, ' value modified');
end;

procedure TValueLink.ValueUpdate;
begin
  Writeln(FName, ' value update');
end;

function TWatched.CanObserve(const ID: Integer): Boolean;
begin
  Result := (ID = TObserverMapping.EditLinkID) or (ID = TObserverMapping.PositionLinkID)
    or (ID = TObserverMapping.ControlValueID) or (ID = CustomID);
end;

procedure TWatched.ObserverAdded(const ID: Integer; const Observer: IObserver);
begin
  Writeln('added ', ID, ', active ', Observer.Active);
end;

constructor TItem.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

function TItem.GetName: string;
begin
  Result := FName;
end;

function NameOf(const Item: IInterface): string;
begin
  Result := (Item as INamed).GetName;
end;

{ Kept apart, so that the lists and observers they get go when they end (Delphi releases a routine's temporaries at its
  end). }
function MultiCastCount(Observers: TObservers; ID: Integer): Integer;
var
  List: IInterfaceList;
begin
  List := Observers.GetMultiCastObserver(ID);
  Result := List.Count;
end;

function SingleCastIs(Observers: TObservers; ID: Integer; const Expected: IInterface): Boolean;
var
  Found: IInterface;
begin
  Found := Observers.GetSingleCastObserver(ID);
  Result := Found = Expected;
end;

function ObservingIs(Observers: TObservers; ID: Integer; const Expected: IInterface): string;
var
  Found: IInterface;
begin
  Result := BoolToStr(Observers.TryIsObserving(ID, Found), True) + ' ' + BoolToStr(Found = Expected, True);
end;

procedure Attempt(const What: string; Proc: TProc);
begin
  try
    Proc;
    Writeln(What, ': no error');
  except
    on E: Exception do
      Writeln(What, ': ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Observers;
var
  C, Plain: TWatched;
  Edit, Second: IEditLinkObserver;
  Position: IPositionLinkObserver;
  Toggled: IObserver;
  OldPosition: IPositionLinkObserver170;
  Value: IControlValueObserver;
  Other: IInterface;
  Allowed: Boolean;
begin
  CustomID := TObserverMapping.GetObserverID('Custom');
  Writeln('IDs ', CustomID, ' ', TObserverMapping.GetObserverID('Other'), ' ', TObserverMapping.GetObserverID('CUSTOM'));
  C := TWatched.Create(nil);
  Writeln('observing an edit link ', C.Observers.IsObserving(TObserverMapping.EditLinkID));
  Writeln('allow change ', TLinkObservers.AllowControlChange(C));
  TLinkObservers.ControlChanged(C);

  Edit := TEditLink.Create('edit');
  C.Observers.AddObserver(TObserverMapping.EditLinkID, Edit);
  Writeln('observing an edit link ', C.Observers.IsObserving(TObserverMapping.EditLinkID));
  Writeln('valid 5 ', TLinkObservers.EditLinkIsValidChar(C.Observers, '5'), ', valid x ',
    TLinkObservers.EditLinkIsValidChar(C.Observers, 'x'));
  Writeln('editing ', TLinkObservers.EditLinkIsEditing(C.Observers));
  TLinkObservers.ControlChanged(C);
  Writeln('editing ', TLinkObservers.EditLinkIsEditing(C.Observers), ', modified ',
    TLinkObservers.EditLinkIsModified(C.Observers));

  Position := TPositionLink.Create('position');
  OldPosition := TOldPositionLink.Create('old position');
  Value := TValueLink.Create('value');
  C.Observers.AddObserver(TObserverMapping.PositionLinkID, Position);
  C.Observers.AddObserver(TObserverMapping.PositionLinkID, OldPosition);
  C.Observers.AddObserver([TObserverMapping.ControlValueID, CustomID], Value);
  Writeln('control changed');
  TLinkObservers.ControlChanged(C);
  Writeln('selection changed');
  TLinkObservers.ListSelectionChanged(C.Observers);
  TLinkObservers.PositionLinkPosChanging(C.Observers);
  Writeln('custom ', C.Observers.IsObserving(CustomID), ', its multi cast observers ',
    MultiCastCount(C.Observers, CustomID));

  Second := TEditLink.Create('second');
  Attempt('a second edit link', procedure begin C.Observers.AddObserver(TObserverMapping.EditLinkID, Second); end);
  Second.IsReadOnly := True;
  Attempt('a read-only edit link', procedure begin C.Observers.AddObserver(TObserverMapping.EditLinkID, Second); end);
  Writeln('the single cast one is the first ', SingleCastIs(C.Observers, TObserverMapping.EditLinkID, Edit));
  Other := TInterfacedObject.Create;
  Attempt('no observer', procedure begin C.Observers.AddObserver(TObserverMapping.ControlValueID, Other); end);
  Attempt('an iterator', procedure begin C.Observers.AddObserver(TObserverMapping.IteratorLinkID, Value); end);
  Attempt('multi cast edit links', procedure begin C.Observers.GetMultiCastObserver(TObserverMapping.EditLinkID); end);
  Attempt('single cast positions', procedure begin C.Observers.GetSingleCastObserver(TObserverMapping.PositionLinkID); end);
  Attempt('iterator finish', procedure begin TLinkObservers.IteratorLinkFinish(C.Observers); end);

  Toggled := Position as IObserver;
  Toggled.OnObserverToggle :=
    procedure(const AObserver: IObserver; const Active: Boolean)
    begin
      Writeln('toggled ', Active);
    end;
  Toggled.Active := False;
  TLinkObservers.PositionLinkPosChanged(C.Observers);
  Writeln('observing a position ', ObservingIs(C.Observers, TObserverMapping.PositionLinkID, OldPosition));
  OldPosition.PosChanged;
  C.Observers.RemoveObserver(TObserverMapping.PositionLinkID, OldPosition);
  Writeln('observing a position ', C.Observers.IsObserving(TObserverMapping.PositionLinkID));
  Toggled.Active := True;
  Writeln('observing a position ', C.Observers.IsObserving(TObserverMapping.PositionLinkID));
  C.Observers.RemoveObserver(TObserverMapping.PositionLinkID, Position);
  C.Observers.RemoveObserver([TObserverMapping.ControlValueID, CustomID], Value);
  Writeln('observing a value ', C.Observers.IsObserving(TObserverMapping.ControlValueID), ', custom ',
    C.Observers.IsObserving(CustomID));
  Position := nil;
  Toggled := nil;
  OldPosition := nil;
  Value := nil;
  Other := nil;

  Plain := TWatched.Create(nil);
  Attempt('a plain edit link', procedure begin TLinkObservers.EditLinkUpdate(Plain.Observers); end);
  Plain.Free;

  Writeln('selection changed, not editing');
  TLinkObservers.EditLinkReset(C.Observers);
  TLinkObservers.ListSelectionChanged(C.Observers);
  TLinkObservers.EditLinkSetIsReadOnly(C.Observers, True);
  Allowed := TLinkObservers.AllowControlChange(C);
  Writeln('read-only ', TLinkObservers.EditLinkIsReadOnly(C.Observers), ', allow change ', Allowed);
  Second := nil;
  Writeln('freeing the component');
  C.Free;
  Writeln('freed the component');
  { Delphi's TLinkObservers.EditLink... are inline: their temporaries hold the edit link until this routine ends. }
  Edit := nil;
end;

procedure Lists;
var
  Obj: TInterfaceList;
  L: IInterfaceList;
  A, B, C, X, Y: IInterface;
  Text: string;
begin
  Obj := TInterfaceList.Create;
  L := Obj;
  A := TItem.Create('a');
  B := TItem.Create('b');
  C := TItem.Create('c');
  L.Add(A);
  L.Add(B);
  L.Add(C);
  L.Insert(0, B);
  Writeln('count ', L.Count, ', index of a ', L.IndexOf(A), ', of b ', L.IndexOf(B), ', from the end ',
    Obj.IndexOfItem(B, TList.TDirection.FromEnd));
  Text := '';
  for X in Obj do
    Text := Text + NameOf(X);
  Writeln('items ', Text);
  L.Exchange(0, 3);
  Y := TItem.Create('y');
  Writeln('first ', NameOf(L.First), ', last ', NameOf(L.Last), ', removed b at ', L.Remove(B), ', a at ',
    Obj.RemoveItem(A, TList.TDirection.FromEnd), ', y at ', L.Remove(Y));
  Writeln('count ', L.Count, ', item 0 ', NameOf(L[0]), ', item 1 ', NameOf(L[1]));
  Attempt('item 5', procedure begin Y := L[5]; end);
  Attempt('put 2', procedure begin L[2] := A; end);
  L.Delete(0);
  Attempt('delete 4', procedure begin L.Delete(4); end);
  L.Clear;
  Attempt('first of none', procedure begin L.First; end);
  L.Count := 2;
  Writeln('count ', L.Count, ', item 1 nil ', L[1] = nil, ', expand ', Obj.Expand = Obj);
end;

begin
  Observers;
  Lists;
end.

(* Output:
IDs 101 102 101
observing an edit link FALSE
allow change TRUE
added 1, active TRUE
observing an edit link TRUE
valid 5 TRUE, valid x FALSE
editing FALSE
edit edit
edit modified
edit update
editing TRUE, modified TRUE
added 3, active TRUE
added 3, active TRUE
added 4, active TRUE
added 101, active TRUE
control changed
edit edit
edit modified
edit update
value value modified
value value update
position position changed
old position position changed (170)
selection changed
edit modified
edit update
position position changed
old position position changed (170)
value value modified
position position changing
custom TRUE, its multi cast observers 1
a second edit link: EObserverException: Cannot have multiple single cast observers added to the observers collection
added 1, active TRUE
a read-only edit link: no error
the single cast one is the first TRUE
no observer: EObserverException: The object does not implement the observer interface
an iterator: EObserverException: Observer is not supported
multi cast edit links: EObserverException: No multi cast observer with ID 1 was added to the observer collection
single cast positions: EObserverException: No single cast observer with ID 3 was added to the observer collection
iterator finish: EObserverException: No multi cast observer with ID 5 was added to the observer collection
toggled FALSE
old position position changed (170)
observing a position True True
old position position changed (170)
observing a position FALSE
toggled TRUE
observing a position TRUE
observing a value FALSE, custom FALSE
freed position
freed old position
freed value
a plain edit link: EObserverException: Observer is not available
selection changed, not editing
edit reset
edit reset
edit edit
read-only TRUE, allow change FALSE
freeing the component
freed second
freed the component
freed edit
count 4, index of a 1, of b 0, from the end 2
items babc
first c, last b, removed b at 2, a at 1, y at -1
count 2, item 0 c, item 1 b
item 5: EListError: List index out of bounds (5).  TInterfaceList range is 0..1
put 2: EListError: List index out of bounds (2).  TInterfaceList range is 0..1
delete 4: EListError: List index out of bounds (4).  TInterfaceList range is 0..0
first of none: EListError: List index out of bounds (0).  TInterfaceList is empty
count 2, item 1 nil TRUE, expand TRUE
*)
