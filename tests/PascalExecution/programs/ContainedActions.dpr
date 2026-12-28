program ContainedActions;
{ System.Actions (TO-DO-PAS "Compile VCL: System.Actions"), as Vcl.ActnList and the VCL's action links use it: a
  TContainedAction's defaults; each property's setter telling the action's TContainedActionLinks (not a plain link)
  before it takes the value, then Change, nothing for the same value; the Caption following the Name only where they
  were equal, the action has no links and is not loading; Execute, Update, HandleShortCut and DoHint, a link's Execute
  and Update; IsCaptionLinked and the others; TCustomShortCutList's ShortCuts and IndexOfShortCut, the secondary
  shortcuts made by CreateShortCutList when first asked for (none by TContainedAction's), set as a copy; Assign of an
  action to another (the properties' order, Tag and the events, not Category or DisableIfNoHandler). A
  TContainedActionList: its actions, Index (beyond the list its nearest end), SetChildOrder, the enumerator, Actions[I]
  := X assigning X, Category's change calling the list's Change and each action's, SameCategory and EnumByCategory (a
  method and an anonymous method), ExecuteAction and UpdateAction through its events, SetParentComponent, GetChildren;
  Checked in a group above 0 unchecking the others, a GroupIndex given meeting a checked action unchecking this one;
  the states (Suspended, Enabled kept and forced by asSuspendedEnabled, given back and each action updated at asNormal,
  a link's Update refused while suspended, OnStateChange); a list freeing its actions, an action freed or removed by
  its owner leaving its list; the registration procedures (EActionError without them) and the shortcuts registered; a
  list and its actions written to a stream and read back. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.UITypes, System.Actions;

type
  TKeys = class(TCustomShortCutList)
  public
    function Add(const S: string): Integer; override;
  end;

  TClientLink = class(TContainedActionLink)
  protected
    procedure SetAutoCheck(Value: Boolean); override;
    procedure SetCaption(const Value: string); override;
    procedure SetChecked(Value: Boolean); override;
    procedure SetEnabled(Value: Boolean); override;
    procedure SetGroupIndex(Value: Integer); override;
    procedure SetHelpContext(Value: THelpContext); override;
    procedure SetHelpKeyword(const Value: string); override;
    procedure SetHelpType(Value: THelpType); override;
    procedure SetHint(const Value: string); override;
    procedure SetImageIndex(Value: Integer); override;
    procedure SetShortCut(Value: System.Classes.TShortCut); override;
    procedure SetVisible(Value: Boolean); override;
    procedure SetStatusAction(const Value: TStatusAction); override;
    procedure SetOnExecute(Value: TNotifyEvent); override;
  public
    Name: string;
    function Linked: string;
  end;

  TAct = class(TContainedAction)
  protected
    procedure Change; override;
    function CreateShortCutList: TCustomShortCutList; override;
  public
    destructor Destroy; override;
    function ByShortCut: Boolean;
    function Saved: Boolean;
    function KeysMade: Boolean;
  published
    property Caption;
    property Checked;
    property Enabled;
    property GroupIndex;
    property Hint;
    property ImageIndex;
    property ShortCut;
  end;

  TActs = class(TContainedActionList)
  public
    function Same(const Source, Dest: string; Sub: Boolean): Boolean;
    procedure Add(A: TContainedAction);
    procedure Remove(A: TContainedAction);
    procedure Order(A: TComponent; I: Integer);
    procedure Hook;
  published
    property State;
  end;

  TBox = class(TComponent)
  protected
    procedure GetChildren(Proc: TGetChildProc; Root: TComponent); override;
  end;

  TLog = class
    procedure Changed(Sender: TObject);
    procedure Exec(Sender: TObject);
    procedure Upd(Sender: TObject);
    procedure Hint(var HintStr: string; var CanShow: Boolean);
    procedure Refuse(var HintStr: string; var CanShow: Boolean);
    procedure ListChanged(Sender: TObject);
    procedure StateChanged(Sender: TObject);
    procedure ListExec(Action: TBasicAction; var Handled: Boolean);
    procedure ListUpd(Action: TBasicAction; var Handled: Boolean);
    procedure Child(Child: TComponent);
    procedure Enum(const Action: TContainedAction; var Done: Boolean);
    procedure ActionClasses(const Category: string; ActionClass: TBasicActionClass; Info: Pointer);
  end;

var
  Log: TLog;

function TKeys.Add(const S: string): Integer;
begin
  Result := inherited Add(S);
  Objects[Result] := TObject(Pointer(NativeInt(Length(S) * 100)));
end;

procedure TClientLink.SetAutoCheck(Value: Boolean); begin Writeln('    ', Name, '.SetAutoCheck ', Value); end;
procedure TClientLink.SetCaption(const Value: string); begin Writeln('    ', Name, '.SetCaption ', Value, ' (was ', TContainedAction(Action).Caption, ')'); end;
procedure TClientLink.SetChecked(Value: Boolean); begin Writeln('    ', Name, '.SetChecked ', Value, ' (was ', TContainedAction(Action).Checked, ')'); end;
procedure TClientLink.SetEnabled(Value: Boolean); begin Writeln('    ', Name, '.SetEnabled ', Value, ' (was ', TContainedAction(Action).Enabled, ')'); end;
procedure TClientLink.SetGroupIndex(Value: Integer); begin Writeln('    ', Name, '.SetGroupIndex ', Value); end;
procedure TClientLink.SetHelpContext(Value: THelpContext); begin Writeln('    ', Name, '.SetHelpContext ', Value); end;
procedure TClientLink.SetHelpKeyword(const Value: string); begin Writeln('    ', Name, '.SetHelpKeyword ', Value); end;
procedure TClientLink.SetHelpType(Value: THelpType); begin Writeln('    ', Name, '.SetHelpType ', Ord(Value)); end;
procedure TClientLink.SetHint(const Value: string); begin Writeln('    ', Name, '.SetHint ', Value); end;
procedure TClientLink.SetImageIndex(Value: Integer); begin Writeln('    ', Name, '.SetImageIndex ', Value); end;
procedure TClientLink.SetShortCut(Value: System.Classes.TShortCut); begin Writeln('    ', Name, '.SetShortCut ', Value); end;
procedure TClientLink.SetVisible(Value: Boolean); begin Writeln('    ', Name, '.SetVisible ', Value); end;
procedure TClientLink.SetStatusAction(const Value: TStatusAction); begin Writeln('    ', Name, '.SetStatusAction ', Ord(Value)); end;
procedure TClientLink.SetOnExecute(Value: TNotifyEvent); begin Writeln('    ', Name, '.SetOnExecute ', Assigned(Value)); end;

function TClientLink.Linked: string;

  function Letter(B: Boolean): string;
  begin
    if B then Result := 'T' else Result := 'F';
  end;

begin
  Result := Letter(IsCaptionLinked) + Letter(IsCheckedLinked) + Letter(IsEnabledLinked) + Letter(IsGroupIndexLinked) +
    Letter(IsHelpContextLinked) + Letter(IsHelpLinked) + Letter(IsHintLinked) + Letter(IsImageIndexLinked) +
    Letter(IsShortCutLinked) + Letter(IsVisibleLinked) + Letter(IsStatusActionLinked) + Letter(IsOnExecuteLinked);
end;

procedure TAct.Change;
begin
  Writeln('    ', Name, '.Change');
  inherited;
end;

function TAct.CreateShortCutList: TCustomShortCutList;
begin
  Writeln('    ', Name, '.CreateShortCutList');
  Result := TKeys.Create;
end;

destructor TAct.Destroy;
begin
  Writeln('    ', Name, '.Destroy');
  inherited;
end;

function TAct.ByShortCut: Boolean;
begin
  Result := HandleShortCut;
end;

function TAct.Saved: Boolean;
begin
  Result := SavedEnabledState;
end;

function TAct.KeysMade: Boolean;
begin
  Result := SecondaryShortCutsCreated;
end;

function TActs.Same(const Source, Dest: string; Sub: Boolean): Boolean;
begin
  Result := SameCategory(Source, Dest, Sub);
end;

procedure TActs.Add(A: TContainedAction);
begin
  AddAction(A);
end;

procedure TActs.Remove(A: TContainedAction);
begin
  RemoveAction(A);
end;

procedure TActs.Order(A: TComponent; I: Integer);
begin
  SetChildOrder(A, I);
end;

procedure TActs.Hook;
begin
  OnChange := Log.ListChanged;
  OnExecute := Log.ListExec;
  OnUpdate := Log.ListUpd;
  OnStateChange := Log.StateChanged;
end;

procedure TBox.GetChildren(Proc: TGetChildProc; Root: TComponent);
var
  I: Integer;
begin
  for I := 0 to ComponentCount - 1 do
    if not Components[I].HasParent then
      Proc(Components[I]);
end;

procedure TLog.Changed(Sender: TObject);
begin
  Writeln('    OnChange ', TComponent(Sender).Name);
end;

procedure TLog.Exec(Sender: TObject);
begin
  Writeln('    OnExecute ', TComponent(Sender).Name);
end;

procedure TLog.Upd(Sender: TObject);
begin
  Writeln('    OnUpdate ', TComponent(Sender).Name, ' enabled ', TContainedAction(Sender).Enabled);
end;

procedure TLog.Hint(var HintStr: string; var CanShow: Boolean);
begin
  Writeln('    OnHint "', HintStr, '" ', CanShow);
  HintStr := HintStr + '!';
end;

procedure TLog.Refuse(var HintStr: string; var CanShow: Boolean);
begin
  CanShow := False;
end;

procedure TLog.ListChanged(Sender: TObject);
begin
  Writeln('    list OnChange');
end;

procedure TLog.StateChanged(Sender: TObject);
begin
  Writeln('    list OnStateChange ', Ord(TContainedActionList(Sender).State));
end;

procedure TLog.ListExec(Action: TBasicAction; var Handled: Boolean);
begin
  Writeln('    list OnExecute ', Action.Name, ' ', Handled);
  Handled := Action.Name = 'B';
end;

procedure TLog.ListUpd(Action: TBasicAction; var Handled: Boolean);
begin
  Writeln('    list OnUpdate ', Action.Name, ' ', Handled);
  Handled := Action.Name = 'C';
end;

procedure TLog.Child(Child: TComponent);
begin
  Writeln('    child ', Child.Name);
end;

procedure TLog.Enum(const Action: TContainedAction; var Done: Boolean);
begin
  Writeln('    enum ', Action.Name, ' ', Action.Category, ' ', Done);
  Done := Action.Name = 'C';
end;

procedure TLog.ActionClasses(const Category: string; ActionClass: TBasicActionClass; Info: Pointer);
begin
  Writeln('    class ', Category, ' ', ActionClass.ClassName, ' ', NativeInt(Info));
end;

procedure RegProc(const CategoryName: string; const AClasses: array of TBasicActionClass; Resource: TComponentClass);
begin
  Writeln('    RegisterActionsProc ', CategoryName, ' ', Length(AClasses), ' ', AClasses[0].ClassName, ' ', Resource = nil);
end;

procedure UnregProc(const AClasses: array of TBasicActionClass);
begin
  Writeln('    UnRegisterActionsProc ', Length(AClasses));
end;

procedure EnumProc(Proc: TEnumActionProc; Info: Pointer; const FrameworkType: string);
begin
  Writeln('    EnumRegisteredActionsProc "', FrameworkType, '"');
  Proc('Edit', TAct, Info);
end;

function CreateProc(AOwner: TComponent; ActionClass: TBasicActionClass; const FrameworkType: string): TBasicAction;
begin
  Writeln('    CreateActionProc ', ActionClass.ClassName, ' "', FrameworkType, '"');
  Result := ActionClass.Create(AOwner);
end;

procedure ShowList(L: TContainedActionList);
var
  I: Integer;
  X: TContainedAction;
begin
  Write('  count ', L.ActionCount, ':');
  for I := 0 to L.ActionCount - 1 do
    Write(' ', L.Actions[I].Name, '(', L[I].Index, ')');
  Write(' |');
  for X in L do
    Write(' ', X.Name);
  Writeln;
end;

procedure ShowState(A: TAct);
begin
  Writeln('  ', A.Name, ' enabled ', A.Enabled, ' saved ', A.Saved, ' suspended ', A.Suspended);
end;

procedure ShowShortCuts;
var
  I: Integer;
begin
  Write('  registered ', RegisteredShortCutCount, ':');
  for I := 0 to RegisteredShortCutCount - 1 do
    Write(' ', RegisteredShortCut(I));
  Writeln;
end;

function Make(const Name: string; L: TContainedActionList; Owner: TComponent = nil): TAct;
begin
  Result := TAct.Create(Owner);
  Result.Name := Name;
  if L <> nil then
    Result.ActionList := L;
end;

procedure Defaults;
var
  A: TContainedAction;
begin
  Writeln('defaults');
  A := TContainedAction.Create(nil);
  Writeln('  caption "', A.Caption, '" enabled ', A.Enabled, ' visible ', A.Visible, ' checked ', A.Checked, ' autocheck ',
    A.AutoCheck, ' group ', A.GroupIndex, ' helpcontext ', A.HelpContext, ' keyword "', A.HelpKeyword, '" helptype ',
    Ord(A.HelpType));
  Writeln('  hint "', A.Hint, '" shortcut ', A.ShortCut, ' image ', A.ImageIndex, ' disable ', A.DisableIfNoHandler,
    ' category "', A.Category, '" index ', A.Index, ' suspended ', A.Suspended, ' status ', Ord(A.StatusAction),
    ' parent ', A.HasParent, ' ', A.GetParentComponent = nil, ' keys ', A.SecondaryShortCuts = nil);
  A.Free;
end;

procedure Setters;
var
  A: TAct;
  L1: TClientLink;
  BL: TBasicActionLink;
  S: string;
  R: Boolean;
begin
  Writeln('setters');
  A := TAct.Create(nil);
  A.Name := 'A';
  A.OnChange := Log.Changed;
  L1 := TClientLink.Create(nil);
  L1.Name := 'L1';
  L1.Action := A;
  BL := TBasicActionLink.Create(nil);
  BL.Action := A;
  Writeln('  Caption := Open');
  A.Caption := 'Open';
  A.Caption := 'Open';
  Writeln('  Checked := True');
  A.Checked := True;
  A.Checked := True;
  Writeln('  Enabled := False');
  A.Enabled := False;
  A.Enabled := False;
  Writeln('  Visible := False');
  A.Visible := False;
  Writeln('  AutoCheck := True');
  A.AutoCheck := True;
  Writeln('  GroupIndex := 3');
  A.GroupIndex := 3;
  Writeln('  HelpContext := 7');
  A.HelpContext := 7;
  Writeln('  HelpKeyword := kw');
  A.HelpKeyword := 'kw';
  Writeln('  HelpType := htContext');
  A.HelpType := htContext;
  Writeln('  Hint := tip|long');
  A.Hint := 'tip|long';
  Writeln('  ImageIndex := 5');
  A.ImageIndex := 5;
  Writeln('  ShortCut := 16463');
  A.ShortCut := 16463;
  Writeln('  StatusAction := saValid');
  A.StatusAction := saValid;
  Writeln('  Category, DisableIfNoHandler, OnUpdate, OnHint');
  A.Category := 'File';
  A.DisableIfNoHandler := True;
  A.OnUpdate := Log.Upd;
  A.OnHint := Log.Hint;
  Writeln('  OnExecute := Exec');
  A.OnExecute := Log.Exec;
  Writeln('  Name := Other: links keep the caption');
  A.Name := 'Open';
  A.Name := 'Other';
  Writeln('  caption ', A.Caption);
  Writeln('  Execute');
  R := A.Execute;
  Writeln('  = ', R, ' checked ', A.Checked);
  Writeln('  Update');
  R := A.Update;
  Writeln('  = ', R);
  Writeln('  HandleShortCut');
  R := A.ByShortCut;
  Writeln('  = ', R);
  Writeln('  link Execute, Update');
  R := L1.Execute(nil);
  Writeln('  = ', R);
  R := L1.Update;
  Writeln('  = ', R);
  S := 'hello';
  R := A.DoHint(S);
  Writeln('  DoHint = ', R, ' "', S, '"');
  A.OnHint := Log.Refuse;
  S := 'two';
  R := A.DoHint(S);
  Writeln('  DoHint = ', R, ' "', S, '"');
  A.OnHint := nil;
  R := A.DoHint(S);
  Writeln('  DoHint = ', R, ' "', S, '"');
  Writeln('  OnExecute := nil');
  A.OnExecute := nil;
  R := A.Execute;
  Writeln('  Execute = ', R);
  Writeln('  linked ', L1.Linked);
  L1.Action := nil;
  Writeln('  linked without an action ', L1.Linked);
  BL.Free;
  L1.Free;
  A.Free;
end;

procedure Names;
var
  A: TAct;
begin
  Writeln('names');
  A := TAct.Create(nil);
  A.Name := 'X';
  A.Name := 'Y';
  Writeln('  ', A.Name, ' "', A.Caption, '"');
  A.Caption := '';
  A.Name := 'Z';
  Writeln('  ', A.Name, ' "', A.Caption, '"');
  A.Name := '';
  A.Name := 'W';
  Writeln('  ', A.Name, ' "', A.Caption, '"');
  A.Caption := 'V';
  A.Name := 'V';
  A.Name := 'U';
  Writeln('  ', A.Name, ' "', A.Caption, '"');
  A.Free;
end;

procedure ShortCutLists;
var
  A, B: TAct;
  Bare: TContainedAction;
  K: TCustomShortCutList;
  I: Integer;
begin
  Writeln('shortcut lists');
  Bare := TContainedAction.Create(nil);
  Writeln('  bare ', Bare.SecondaryShortCuts = nil);
  Bare.Free;
  A := Make('A', nil);
  Writeln('  made ', A.KeysMade);
  K := A.SecondaryShortCuts;
  Writeln('  made ', A.KeysMade, ' ', K.ClassName, ' ', K.Count);
  K.Add('Ctrl+B');
  K.Add('Alt+F4');
  K.AddObject('F1', TObject(Pointer(112)));
  K.AddObject('Shift+F1', nil);
  for I := 0 to K.Count - 1 do
    Writeln('  ', I, ' ', K[I], ' ', K.ShortCuts[I]);
  Writeln('  by shortcut ', K.IndexOfShortCut(600), ' ', K.IndexOfShortCut(112), ' ', K.IndexOfShortCut(0), ' ',
    K.IndexOfShortCut(77));
  K.CaseSensitive := True;
  Writeln('  by text ', K.IndexOfShortCut('Alt+F4'), ' ', K.IndexOfShortCut('alt+f4'), ' ', K.IndexOfShortCut('F1'), ' ',
    K.IndexOfShortCut('Nope'), ' ', K.IndexOfShortCut(''), ' ', K.IndexOfShortCut('shift+' + #$D6));
  B := Make('B', nil);
  B.SecondaryShortCuts := K;
  Writeln('  copied ', B.SecondaryShortCuts.Count, ' ', B.SecondaryShortCuts <> K, ' ', B.SecondaryShortCuts.ShortCuts[2]);
  try
    B.SecondaryShortCuts := nil;
  except
    on E: Exception do
      Writeln('  ', E.ClassName, ': ', E.Message);
  end;
  A.Free;
  B.Free;
end;

procedure Assigning;
var
  A, B, C: TAct;
  LB: TClientLink;
  Other: TComponent;
begin
  Writeln('assign');
  A := Make('A', nil);
  A.Caption := 'Cap'; A.Checked := True; A.Enabled := False; A.Visible := False; A.AutoCheck := True;
  A.GroupIndex := 2; A.HelpContext := 3; A.HelpKeyword := 'k'; A.HelpType := htContext; A.Hint := 'h';
  A.ImageIndex := 4; A.ShortCut := 5; A.StatusAction := saError; A.Category := 'Cat'; A.Tag := 8;
  A.OnExecute := Log.Exec; A.OnUpdate := Log.Upd; A.OnHint := Log.Hint; A.DisableIfNoHandler := True;
  A.SecondaryShortCuts.Add('Ctrl+Q');
  B := Make('B', nil);
  LB := TClientLink.Create(nil);
  LB.Name := 'LB';
  LB.Action := B;
  Writeln('  B.Assign(A)');
  B.Assign(A);
  Writeln('  B "', B.Caption, '" ', B.Checked, ' ', B.Enabled, ' ', B.Visible, ' ', B.AutoCheck, ' ', B.GroupIndex, ' ',
    B.HelpContext, ' ', B.HelpKeyword, ' ', Ord(B.HelpType), ' ', B.Hint, ' ', B.ImageIndex, ' ', B.ShortCut, ' ',
    Ord(B.StatusAction), ' "', B.Category, '" ', B.Tag, ' ', Assigned(B.OnExecute), Assigned(B.OnUpdate),
    Assigned(B.OnHint), ' ', B.DisableIfNoHandler, ' ', B.SecondaryShortCuts.Count);
  C := Make('C', nil);
  Writeln('  B.Assign(C)');
  B.Assign(C);
  Writeln('  B keys ', B.SecondaryShortCuts.Count, ' C made ', C.KeysMade);
  Other := TComponent.Create(nil);
  try
    A.Assign(Other);
  except
    on E: Exception do
      Writeln('  ', E.ClassName, ': ', E.Message);
  end;
  try
    Other.Assign(A);
  except
    on E: Exception do
      Writeln('  ', E.ClassName, ': ', E.Message);
  end;
  Other.Free;
  LB.Free;
  A.Free;
  B.Free;
  C.Free;
end;

procedure Lists;
var
  L, L2: TActs;
  A, B, C, D, E: TAct;
  Owner: TComponent;
  R: Boolean;
  Count: Integer;
begin
  Writeln('lists');
  Owner := TComponent.Create(nil);
  L := TActs.Create(Owner);
  L.Name := 'L';
  Writeln('  count ', L.ActionCount, ' state ', Ord(L.State));
  L.Hook;
  A := Make('A', L, Owner);
  Writeln('  A index ', A.Index, ' parent ', A.HasParent, ' ', A.GetParentComponent = L);
  B := Make('B', L, Owner);
  C := Make('C', L);
  D := Make('D', L, Owner);
  ShowList(L);
  Writeln('  D.Index := 0, 9, -1; B.Index := 9');
  D.Index := 0;
  ShowList(L);
  D.Index := 9;
  ShowList(L);
  D.Index := -1;
  ShowList(L);
  B.Index := 9;
  ShowList(L);
  Writeln('  SetChildOrder(B, 1)');
  L.Order(B, 1);
  ShowList(L);
  try
    L.Actions[9].Tag := 1;
  except
    on X: Exception do
      Writeln('  ', X.ClassName);
  end;
  Writeln('  Actions[0] := E');
  E := Make('E', nil);
  E.Hint := 'from E';
  L.Actions[0] := E;
  Writeln('  [0] ', L[0].Name, ' "', L[0].Caption, '" ', L[0].Hint, ' E listed ', E.ActionList <> nil);
  Writeln('  GetChildren(Owner), (nil)');
  L.GetChildren(Log.Child, Owner);
  L.GetChildren(Log.Child, nil);
  Writeln('  Category := File');
  A.Category := 'File';
  A.Category := 'File';
  B.OnChange := Log.Changed;
  B.Category := 'File.Open';
  C.Category := 'file';
  D.Category := 'Filer';
  Writeln('  same ', L.Same('File', 'File.Open', True), L.Same('File', 'File.Open', False), L.Same('File', 'file', False),
    L.Same('File', 'Filer', True), L.Same('File.Open', 'File', True), L.Same('', '', True), L.Same('', '.x', True),
    L.Same('File', 'File.', True), L.Same('File.', 'File.Open', True), L.Same('A.B', 'a.b.c', True),
    L.Same(#$C4, #$E4, False), L.Same(#$C4, #$E4 + '.X', True), L.Same(#$C4 + '.', #$E4 + '.X', True));
  Writeln('  EnumByCategory File, with subcategories');
  R := L.EnumByCategory(Log.Enum, 'File', True);
  Writeln('  = ', R);
  Writeln('  EnumByCategory File');
  R := L.EnumByCategory(Log.Enum, 'File', False);
  Writeln('  = ', R);
  Count := 0;
  R := L.EnumByCategory(
    procedure(const Action: TContainedAction; var Done: Boolean)
    begin
      Inc(Count);
      Writeln('    anonymous ', Action.Name);
    end, 'FILE', True);
  Writeln('  = ', R, ' ', Count);
  R := L.EnumByCategory(Log.Enum, 'Edit', True);
  Writeln('  Edit = ', R);
  Writeln('  ExecuteAction, UpdateAction');
  R := L.ExecuteAction(A);
  Writeln('  = ', R);
  R := L.ExecuteAction(B);
  Writeln('  = ', R);
  R := L.UpdateAction(C);
  Writeln('  = ', R);
  Writeln('  SetParentComponent');
  E.SetParentComponent(Owner);
  E.SetParentComponent(nil);
  Writeln('  E listed ', E.ActionList <> nil);
  E.SetParentComponent(L);
  Writeln('  E listed ', E.ActionList = L);
  E.SetParentComponent(nil);
  Writeln('  E listed ', E.ActionList = L);
  ShowList(L);
  Writeln('  Remove(B), Add(B)');
  L.Remove(B);
  Writeln('  B listed ', B.ActionList <> nil, ' index ', B.Index);
  L.Add(B);
  ShowList(L);
  Writeln('  E.ActionList := L2');
  L2 := TActs.Create(nil);
  E.ActionList := L2;
  ShowList(L);
  ShowList(L2);
  Writeln('  E.ActionList := nil');
  E.ActionList := nil;
  Writeln('  E listed ', E.ActionList <> nil, ' index ', E.Index, ' parent ', E.HasParent);
  E.Index := 2;
  Writeln('  free D');
  D.Free;
  ShowList(L);
  Writeln('  owner removes A');
  Owner.RemoveComponent(A);
  ShowList(L);
  Writeln('  A listed ', A.ActionList <> nil);
  A.Free;
  Writeln('  free L');
  L.OnChange := nil;
  L.Free;
  Writeln('  owner has ', Owner.ComponentCount);
  L2.Free;
  E.Free;
  Owner.Free;
end;

procedure Groups;
var
  L: TActs;
  A, B, C, D: TAct;
  LA, LC: TClientLink;
begin
  Writeln('groups');
  L := TActs.Create(nil);
  A := Make('A', L); B := Make('B', L); C := Make('C', L); D := Make('D', L);
  LA := TClientLink.Create(nil); LA.Name := 'LA'; LA.Action := A;
  LC := TClientLink.Create(nil); LC.Name := 'LC'; LC.Action := C;
  A.GroupIndex := 1; B.GroupIndex := 1; C.GroupIndex := 2; D.GroupIndex := 1;
  Writeln('  A.Checked := True');
  A.Checked := True;
  Writeln('  B.Checked := True');
  B.Checked := True;
  Writeln('  ', A.Checked, ' ', B.Checked, ' ', C.Checked, ' ', D.Checked);
  Writeln('  C.Checked := True, in group 2');
  C.Checked := True;
  Writeln('  C.GroupIndex := 1, where B is checked');
  C.GroupIndex := 1;
  Writeln('  ', B.Checked, ' ', C.Checked);
  Writeln('  B.Checked := False; C.Checked := True; C.GroupIndex := 3, then 1');
  B.Checked := False;
  C.Checked := True;
  C.GroupIndex := 3;
  C.GroupIndex := 1;
  Writeln('  ', B.Checked, ' ', C.Checked);
  Writeln('  A.Checked := True, C checked in its group');
  A.Checked := True;
  Writeln('  ', A.Checked, ' ', C.Checked);
  Writeln('  group 0');
  A.GroupIndex := 0; B.GroupIndex := 0;
  B.Checked := True;
  Writeln('  ', A.Checked, ' ', B.Checked);
  Writeln('  groups below 0');
  A.Checked := False; B.Checked := False;
  A.GroupIndex := -1; B.GroupIndex := -1;
  A.Checked := True;
  B.Checked := True;
  Writeln('  ', A.Checked, ' ', B.Checked);
  Writeln('  D out of the list');
  D.ActionList := nil;
  C.GroupIndex := 4; D.GroupIndex := 4;
  C.Checked := True;
  D.Checked := True;
  Writeln('  ', C.Checked, ' ', D.Checked);
  Writeln('  D.ActionList := L');
  D.ActionList := L;
  Writeln('  ', C.Checked, ' ', D.Checked);
  LA.Free;
  LC.Free;
  L.Free;
end;

procedure States;
var
  L: TActs;
  A, B, C: TAct;
  LB: TClientLink;
  R: Boolean;
begin
  Writeln('states');
  L := TActs.Create(nil);
  L.OnStateChange := Log.StateChanged;
  A := Make('A', L); B := Make('B', L); C := Make('C', L);
  LB := TClientLink.Create(nil); LB.Name := 'LB'; LB.Action := B;
  A.OnUpdate := Log.Upd;
  A.OnExecute := Log.Exec;
  B.OnUpdate := Log.Upd;
  B.Enabled := False;
  ShowState(A);
  Writeln('  State := asSuspended');
  L.State := asSuspended;
  L.State := asSuspended;
  ShowState(A);
  Writeln('  Execute and Update, and through a link');
  R := A.Execute;
  Writeln('  = ', R);
  R := A.Update;
  Writeln('  = ', R);
  R := LB.Execute(nil);
  Writeln('  = ', R);
  R := LB.Update;
  Writeln('  = ', R);
  Writeln('  B.Enabled := True, False while asSuspended');
  B.Enabled := True;
  ShowState(B);
  B.Enabled := False;
  ShowState(B);
  Writeln('  State := asSuspendedEnabled');
  L.State := asSuspendedEnabled;
  ShowState(A);
  ShowState(B);
  Writeln('  B.Enabled := False, True while asSuspendedEnabled');
  B.Enabled := False;
  B.Enabled := True;
  ShowState(B);
  Writeln('  State := asNormal');
  L.State := asNormal;
  ShowState(B);
  Writeln('  asSuspendedEnabled, asSuspended, asNormal');
  L.State := asSuspendedEnabled;
  L.State := asSuspended;
  L.State := asNormal;
  ShowState(B);
  Writeln('  link Update');
  R := LB.Update;
  Writeln('  = ', R);
  LB.Free;
  L.Free;
end;

procedure Registration;
var
  B: TBasicAction;
  I: Integer;
begin
  Writeln('registration');
  Writeln('  ', vDesignAction, ' ', Assigned(RegisterActionsProc), Assigned(UnRegisterActionsProc),
    Assigned(EnumRegisteredActionsProc), Assigned(CreateActionProc));
  try RegisterActions('Edit', [TAct], nil); except on E: Exception do Writeln('  ', E.ClassName, ': ', E.Message); end;
  try UnRegisterActions([TAct]); except on E: Exception do Writeln('  ', E.ClassName, ': ', E.Message); end;
  try EnumRegisteredActions(Log.ActionClasses, nil, 'VCL'); except on E: Exception do Writeln('  ', E.ClassName, ': ', E.Message); end;
  try CreateAction(nil, TAct, 'VCL'); except on E: Exception do Writeln('  ', E.ClassName, ': ', E.Message); end;
  RegisterActionsProc := RegProc;
  UnRegisterActionsProc := UnregProc;
  EnumRegisteredActionsProc := EnumProc;
  CreateActionProc := CreateProc;
  RegisterActions('Edit', [TAct], nil);
  UnRegisterActions([TAct, TContainedAction]);
  EnumRegisteredActions(Log.ActionClasses, Pointer(7), 'VCL');
  EnumRegisteredActions(Log.ActionClasses, nil);
  B := CreateAction(nil, TAct);
  Writeln('  ', B.ClassName);
  B.Free;
  Writeln('shortcuts registered');
  ShowShortCuts;
  I := RegisterShortCut(100);
  Write('  ', I);
  I := RegisterShortCut(200);
  Write(' ', I);
  I := RegisterShortCut(100);
  Write(' ', I);
  I := RegisterShortCut(300, 0);
  Write(' ', I);
  I := RegisterShortCut(400, 9);
  Write(' ', I);
  I := RegisterShortCut(500, 2);
  Write(' ', I);
  I := RegisterShortCut(0);
  Write(' ', I);
  I := RegisterShortCut(600, -5);
  Writeln(' ', I);
  ShowShortCuts;
  Writeln('  ', UnregisterShortCut(200), ' ', UnregisterShortCut(200));
  ShowShortCuts;
  try
    RegisteredShortCut(99);
  except
    on E: Exception do
      Writeln('  ', E.ClassName);
  end;
end;

procedure Streaming;
var
  Box, Box2: TBox;
  L: TActs;
  A, B, C: TAct;
  S: TMemoryStream;
  X: TContainedAction;
begin
  Writeln('streaming');
  RegisterClasses([TAct, TActs]);
  Box := TBox.Create(nil);
  Box.Name := 'Box';
  L := TActs.Create(Box);
  L.Name := 'List1';
  A := Make('Act1', L, Box);
  A.Caption := '';
  A.Category := 'File';
  B := Make('Act2', L, Box);
  B.Caption := 'Second';
  B.Hint := 'h';
  B.Checked := True;
  B.Enabled := False;
  B.ImageIndex := 4;
  B.ShortCut := 16467;
  C := Make('Act3', L, Box);
  C.Index := 0;
  L.State := asSuspended;
  S := TMemoryStream.Create;
  S.WriteComponent(Box);
  S.Position := 0;
  Box2 := TBox.Create(nil);
  S.ReadComponent(Box2);
  L := Box2.FindComponent('List1') as TActs;
  Writeln('  components ', Box2.ComponentCount, ' state ', Ord(L.State));
  for X in L do
    Writeln('  ', X.Name, ' "', X.Caption, '" ', X.Category, ' ', X.Hint, ' ', X.Checked, ' ', X.Enabled, ' ', X.ImageIndex, ' ',
      X.ShortCut, ' ', X.Owner = Box2, ' ', X.GetParentComponent = L);
  S.Free;
  Box2.Free;
  Box.Free;
end;

begin
  Log := TLog.Create;
  Defaults;
  Setters;
  Names;
  ShortCutLists;
  Assigning;
  Lists;
  Groups;
  States;
  Registration;
  Streaming;
  Log.Free;
  Writeln('end');
end.

(* Output:
defaults
  caption "" enabled TRUE visible TRUE checked FALSE autocheck FALSE group 0 helpcontext 0 keyword "" helptype 0
  hint "" shortcut 0 image -1 disable FALSE category "" index -1 suspended FALSE status 0 parent FALSE TRUE keys TRUE
setters
    A.Change
  Caption := Open
    L1.SetCaption Open (was A)
    A.Change
    OnChange A
  Checked := True
    L1.SetChecked TRUE (was FALSE)
    A.Change
    OnChange A
  Enabled := False
    L1.SetEnabled FALSE (was TRUE)
    A.Change
    OnChange A
  Visible := False
    L1.SetVisible FALSE
    A.Change
    OnChange A
  AutoCheck := True
    L1.SetAutoCheck TRUE
    A.Change
    OnChange A
  GroupIndex := 3
    L1.SetGroupIndex 3
    A.Change
    OnChange A
  HelpContext := 7
    L1.SetHelpContext 7
    A.Change
    OnChange A
  HelpKeyword := kw
    L1.SetHelpKeyword kw
    A.Change
    OnChange A
  HelpType := htContext
    L1.SetHelpType 1
    A.Change
    OnChange A
  Hint := tip|long
    L1.SetHint tip|long
    A.Change
    OnChange A
  ImageIndex := 5
    L1.SetImageIndex 5
    A.Change
    OnChange A
  ShortCut := 16463
    L1.SetShortCut 16463
    A.Change
    OnChange A
  StatusAction := saValid
    L1.SetStatusAction 5
    A.Change
    OnChange A
  Category, DisableIfNoHandler, OnUpdate, OnHint
  OnExecute := Exec
    L1.SetOnExecute TRUE
    A.Change
    OnChange A
  Name := Other: links keep the caption
  caption Open
  Execute
    OnExecute Other
  = TRUE checked TRUE
  Update
    OnUpdate Other enabled FALSE
  = TRUE
  HandleShortCut
    OnExecute Other
  = TRUE
  link Execute, Update
    OnExecute Other
  = TRUE
    OnUpdate Other enabled FALSE
  = TRUE
    OnHint "hello" TRUE
  DoHint = TRUE "hello!"
  DoHint = FALSE "two"
  DoHint = TRUE "two"
  OnExecute := nil
    L1.SetOnExecute FALSE
    Other.Change
    OnChange Other
  Execute = FALSE
  linked TTTTTTTTTTTT
  linked without an action FFFFFFFFFFFT
    Other.Destroy
names
    X.Change
    Y.Change
  Y "Y"
    Y.Change
  Z ""
    W.Change
  W "W"
    W.Change
    U.Change
  U "U"
    U.Destroy
shortcut lists
  bare TRUE
    A.Change
  made FALSE
    A.CreateShortCutList
  made TRUE TKeys 0
  0 Ctrl+B 600
  1 Alt+F4 600
  2 F1 112
  3 Shift+F1 0
  by shortcut 0 2 3 -1
  by text 1 1 2 -1 -1 -1
    B.Change
    B.CreateShortCutList
  copied 4 TRUE 112
  EConvertError: Cannot assign a nil to a TKeys
    A.Destroy
    B.Destroy
assign
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.Change
    A.CreateShortCutList
    B.Change
  B.Assign(A)
    LB.SetAutoCheck TRUE
    B.Change
    LB.SetCaption Cap (was B)
    B.Change
    LB.SetChecked TRUE (was FALSE)
    B.Change
    LB.SetEnabled FALSE (was TRUE)
    B.Change
    LB.SetGroupIndex 2
    B.Change
    LB.SetHelpContext 3
    B.Change
    LB.SetHelpKeyword k
    B.Change
    LB.SetHelpType 1
    B.Change
    LB.SetHint h
    B.Change
    LB.SetVisible FALSE
    B.Change
    LB.SetShortCut 5
    B.Change
    B.CreateShortCutList
    LB.SetImageIndex 4
    B.Change
    LB.SetStatusAction 11
    B.Change
    LB.SetOnExecute TRUE
    B.Change
  B "Cap" TRUE FALSE FALSE TRUE 2 3 k 1 h 4 5 11 "" 8 TRUETRUETRUE FALSE 1
    C.Change
  B.Assign(C)
    LB.SetAutoCheck FALSE
    B.Change
    LB.SetCaption C (was Cap)
    B.Change
    LB.SetChecked FALSE (was TRUE)
    B.Change
    LB.SetEnabled TRUE (was FALSE)
    B.Change
    LB.SetGroupIndex 0
    B.Change
    LB.SetHelpContext 0
    B.Change
    LB.SetHelpKeyword 
    B.Change
    LB.SetHelpType 0
    B.Change
    LB.SetHint 
    B.Change
    LB.SetVisible TRUE
    B.Change
    LB.SetShortCut 0
    B.Change
    C.CreateShortCutList
    LB.SetImageIndex -1
    B.Change
    LB.SetStatusAction 0
    B.Change
    LB.SetOnExecute FALSE
    B.Change
  B keys 0 C made TRUE
  EConvertError: Cannot assign a TComponent to a TAct
  EConvertError: Cannot assign a TAct to a TComponent
    A.Destroy
    B.Destroy
    C.Destroy
lists
  count 0 state 0
    A.Change
  A index 0 parent TRUE TRUE
    B.Change
    C.Change
    D.Change
  count 4: A(0) B(1) C(2) D(3) | A B C D
  D.Index := 0, 9, -1; B.Index := 9
  count 4: D(0) A(1) B(2) C(3) | D A B C
  count 4: A(0) B(1) C(2) D(3) | A B C D
  count 4: D(0) A(1) B(2) C(3) | D A B C
  count 4: D(0) A(1) C(2) B(3) | D A C B
  SetChildOrder(B, 1)
  count 4: D(0) B(1) A(2) C(3) | D B A C
  EArgumentOutOfRangeException
  Actions[0] := E
    E.Change
    E.Change
    D.Change
    D.Change
    D.CreateShortCutList
    E.CreateShortCutList
  [0] D "E" from E E listed FALSE
  GetChildren(Owner), (nil)
    child D
    child B
    child A
    child C
  Category := File
    list OnChange
    D.Change
    B.Change
    A.Change
    C.Change
    list OnChange
    D.Change
    B.Change
    OnChange B
    A.Change
    C.Change
    list OnChange
    D.Change
    B.Change
    OnChange B
    A.Change
    C.Change
    list OnChange
    D.Change
    B.Change
    OnChange B
    A.Change
    C.Change
  same TRUEFALSETRUEFALSEFALSETRUEFALSETRUEFALSETRUETRUETRUEFALSE
  EnumByCategory File, with subcategories
    enum B File.Open FALSE
    enum A File FALSE
    enum C file FALSE
  = TRUE
  EnumByCategory File
    enum A File FALSE
    enum C file FALSE
  = TRUE
    anonymous B
    anonymous A
    anonymous C
  = FALSE 3
  Edit = FALSE
  ExecuteAction, UpdateAction
    list OnExecute A FALSE
  = FALSE
    list OnExecute B FALSE
  = TRUE
    list OnUpdate C FALSE
  = TRUE
  SetParentComponent
  E listed FALSE
  E listed TRUE
  E listed TRUE
  count 5: D(0) B(1) A(2) C(3) E(4) | D B A C E
  Remove(B), Add(B)
  B listed FALSE index -1
  count 5: D(0) A(1) C(2) E(3) B(4) | D A C E B
  E.ActionList := L2
  count 4: D(0) A(1) C(2) B(3) | D A C B
  count 1: E(0) | E
  E.ActionList := nil
  E listed FALSE index -1 parent FALSE
  free D
    D.Destroy
  count 3: A(0) C(1) B(2) | A C B
  owner removes A
  count 2: C(0) B(1) | C B
  A listed FALSE
    A.Destroy
  free L
    B.Destroy
    C.Destroy
  owner has 0
    E.Destroy
groups
    A.Change
    B.Change
    C.Change
    D.Change
    LA.SetGroupIndex 1
    A.Change
    B.Change
    LC.SetGroupIndex 2
    C.Change
    D.Change
  A.Checked := True
    LA.SetChecked TRUE (was FALSE)
    A.Change
  B.Checked := True
    LA.SetChecked FALSE (was TRUE)
    A.Change
    B.Change
  FALSE TRUE FALSE FALSE
  C.Checked := True, in group 2
    LC.SetChecked TRUE (was FALSE)
    C.Change
  C.GroupIndex := 1, where B is checked
    LC.SetChecked FALSE (was TRUE)
    LC.SetGroupIndex 1
    C.Change
  TRUE FALSE
  B.Checked := False; C.Checked := True; C.GroupIndex := 3, then 1
    B.Change
    LC.SetChecked TRUE (was FALSE)
    C.Change
    LC.SetGroupIndex 3
    C.Change
    LC.SetGroupIndex 1
    C.Change
  FALSE TRUE
  A.Checked := True, C checked in its group
    LA.SetChecked TRUE (was FALSE)
    LC.SetChecked FALSE (was TRUE)
    C.Change
    A.Change
  TRUE FALSE
  group 0
    LA.SetGroupIndex 0
    A.Change
    B.Change
    B.Change
  TRUE TRUE
  groups below 0
    LA.SetChecked FALSE (was TRUE)
    A.Change
    B.Change
    LA.SetGroupIndex -1
    A.Change
    B.Change
    LA.SetChecked TRUE (was FALSE)
    A.Change
    B.Change
  TRUE TRUE
  D out of the list
    LC.SetGroupIndex 4
    C.Change
    D.Change
    LC.SetChecked TRUE (was FALSE)
    C.Change
    D.Change
  TRUE TRUE
  D.ActionList := L
  TRUE TRUE
    D.Destroy
    C.Destroy
    B.Destroy
    A.Destroy
states
    A.Change
    B.Change
    C.Change
    A.Change
    LB.SetEnabled FALSE (was TRUE)
    B.Change
  A enabled TRUE saved FALSE suspended FALSE
  State := asSuspended
    list OnStateChange 1
  A enabled TRUE saved FALSE suspended TRUE
  Execute and Update, and through a link
    OnExecute A
  = TRUE
    OnUpdate A enabled TRUE
  = TRUE
  = FALSE
  = FALSE
  B.Enabled := True, False while asSuspended
  B enabled TRUE saved FALSE suspended TRUE
  B enabled FALSE saved FALSE suspended TRUE
  State := asSuspendedEnabled
    LB.SetEnabled TRUE (was FALSE)
    B.Change
    list OnStateChange 2
  A enabled TRUE saved TRUE suspended TRUE
  B enabled TRUE saved FALSE suspended TRUE
  B.Enabled := False, True while asSuspendedEnabled
    LB.SetEnabled TRUE (was TRUE)
    B.Change
  B enabled TRUE saved FALSE suspended TRUE
  State := asNormal
    OnUpdate A enabled TRUE
    LB.SetEnabled FALSE (was TRUE)
    B.Change
    OnUpdate B enabled FALSE
    list OnStateChange 0
  B enabled FALSE saved FALSE suspended FALSE
  asSuspendedEnabled, asSuspended, asNormal
    LB.SetEnabled TRUE (was FALSE)
    B.Change
    list OnStateChange 2
    list OnStateChange 1
    OnUpdate A enabled TRUE
    OnUpdate B enabled TRUE
    list OnStateChange 0
  B enabled TRUE saved FALSE suspended FALSE
  link Update
    OnUpdate B enabled TRUE
  = TRUE
    C.Destroy
    B.Destroy
    A.Destroy
registration
  FALSE FALSEFALSEFALSEFALSE
  EActionError: Invalid action registration
  EActionError: Invalid action unregistration
  EActionError: Invalid action enumeration
  EActionError: Invalid action creation
    RegisterActionsProc Edit 1 TAct TRUE
    UnRegisterActionsProc 2
    EnumRegisteredActionsProc "VCL"
    class Edit TAct 7
    EnumRegisteredActionsProc ""
    class Edit TAct 0
    CreateActionProc TAct ""
  TAct
    .Destroy
shortcuts registered
  registered 0:
  0 1 -1 0 3 2 -1 5
  registered 6: 300 100 500 200 400 600
  TRUE FALSE
  registered 5: 300 100 500 400 600
  ERangeError
streaming
    Act1.Change
    Act1.Change
    Act1.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act3.Change
    Act3.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
    Act2.Change
  components 4 state 1
  Act3 "Act3"   FALSE TRUE -1 0 TRUE TRUE
  Act1 "" File  FALSE TRUE -1 0 TRUE TRUE
  Act2 "Second"  h TRUE FALSE 4 16467 TRUE TRUE
    Act2.Destroy
    Act1.Destroy
    Act3.Destroy
    Act3.Destroy
    Act2.Destroy
    Act1.Destroy
end
*)
