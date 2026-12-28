program InterfaceConstraintDescendants;

{ A type argument that is an interface descending from the type parameter's interface constraint, one level down or
  several, with a GUID or without, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Interface Type Argument Descending
  From an Interface Constraint"): a generic class's and a generic record's, two interface constraints of one chain met by an
  interface that descends from both, one instance's type argument given on to another's, the constraint's methods
  called through the argument, the argument held as the constraint's interface, in a field and an array, and counted
  as an interface is. The constraint itself and a class that implements it as before. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IBase = interface
    ['{7B2C0001-0000-4000-8000-000000000001}']
    function Name: string;
  end;

  IMid = interface(IBase)
    ['{7B2C0001-0000-4000-8000-000000000002}']
    function Mid: Integer;
  end;

  ILeaf = interface(IMid)
    ['{7B2C0001-0000-4000-8000-000000000003}']
    function Leaf: Integer;
  end;

  IPlain = interface
    function Plain: Integer;
  end;

  IPlainChild = interface(IPlain)
    function Child: Integer;
  end;

  IPlainGrandchild = interface(IPlainChild)
  end;

  TImpl = class(TInterfacedObject, IBase, IMid, ILeaf, IPlain, IPlainChild, IPlainGrandchild)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Name: string;
    function Mid: Integer;
    function Leaf: Integer;
    function Plain: Integer;
    function Child: Integer;
  end;

  TBox<T: IBase> = class
  private
    FValue: T;
    FAll: TArray<T>;
  public
    constructor Create(const AValue: T);
    destructor Destroy; override;
    function Show: string;
    function Held: IBase;
    procedure Add(const V: T);
    function Names: string;
    class function Of_(const V: T): string;
  end;

  TPlainBox<T: IPlain> = record
    Value: T;
    function Get: Integer;
  end;

  TMidBox<T: IMid> = class
    class function Show(const V: T): string;
  end;

  { Its argument given on to TBox's, whose constraint is met by IMid's descendants. }
  TNested<T: IMid> = class
    class function Show(const V: T): string;
  end;

  TTwo<T: IBase, IPlain> = class
    class function Both(const V: T): string;
  end;

  { Two constraints of one chain, which ILeaf meets. }
  TChain<T: IBase, IMid> = class
    class function Both(const V: T): string;
  end;

constructor TImpl.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TImpl.Destroy;
begin
  WriteLn(' [', FName, ' destroyed]');
  inherited;
end;

function TImpl._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [', FName, ' addref ', Result, ']');
end;

function TImpl._Release: Integer;
begin
  Write(' [', FName, ' release ', RefCount - 1, ']');
  Result := inherited _Release;
end;

function TImpl.Name: string; begin Result := FName; end;
function TImpl.Mid: Integer; begin Result := 2; end;
function TImpl.Leaf: Integer; begin Result := 3; end;
function TImpl.Plain: Integer; begin Result := 4; end;
function TImpl.Child: Integer; begin Result := 5; end;

constructor TBox<T>.Create(const AValue: T);
begin
  inherited Create;
  FValue := AValue;
end;

destructor TBox<T>.Destroy;
begin
  Write('box destroyed');
  inherited;
end;

function TBox<T>.Show: string;
begin
  Result := FValue.Name;
end;

function TBox<T>.Held: IBase;
begin
  Result := FValue;
end;

procedure TBox<T>.Add(const V: T);
begin
  SetLength(FAll, Length(FAll) + 1);
  FAll[High(FAll)] := V;
end;

function TBox<T>.Names: string;
var
  V: T;
begin
  Result := '';
  for V in FAll do
    Result := Result + V.Name + ';';
end;

class function TBox<T>.Of_(const V: T): string;
begin
  Result := V.Name;
end;

function TPlainBox<T>.Get: Integer;
begin
  Result := Value.Plain;
end;

class function TMidBox<T>.Show(const V: T): string;
begin
  Result := V.Name + ' ' + IntToStr(V.Mid);
end;

class function TNested<T>.Show(const V: T): string;
begin
  Result := TBox<T>.Of_(V) + ' ' + TMidBox<T>.Show(V);
end;

class function TTwo<T>.Both(const V: T): string;
begin
  Result := V.Name + ' ' + IntToStr(V.Plain);
end;

class function TChain<T>.Both(const V: T): string;
begin
  Result := V.Name + ' ' + IntToStr(V.Mid);
end;

procedure Run;
var
  O: TImpl;
  L: ILeaf;
  M: IMid;
  B: IBase;
  P: IPlainGrandchild;
  LeafBox: TBox<ILeaf>;
  MidBox: TBox<IMid>;
  PB: TPlainBox<IPlainGrandchild>;
  PC: TPlainBox<IPlainChild>;
begin
  O := TImpl.Create('one');
  Write('L := O'); L := O; WriteLn;
  Write('M := L'); M := L; WriteLn;
  Write('B := L'); B := L; WriteLn;
  Write('TBox<IMid>.Of_(M)'); WriteLn(' ', TBox<IMid>.Of_(M));
  Write('TBox<ILeaf>.Of_(L)'); WriteLn(' ', TBox<ILeaf>.Of_(L));
  Write('TBox<IBase>.Of_(B)'); WriteLn(' ', TBox<IBase>.Of_(B));
  Write('TBox<TImpl>.Of_(O)'); WriteLn(' ', TBox<TImpl>.Of_(O));
  Write('TMidBox<ILeaf>.Show(L)'); WriteLn(' ', TMidBox<ILeaf>.Show(L));
  Write('TNested<ILeaf>.Show(L)'); WriteLn(' ', TNested<ILeaf>.Show(L));
  Write('TNested<IMid>.Show(M)'); WriteLn(' ', TNested<IMid>.Show(M));
  Write('LeafBox := TBox<ILeaf>.Create(L)'); LeafBox := TBox<ILeaf>.Create(L); WriteLn;
  Write('LeafBox.Show'); WriteLn(' ', LeafBox.Show);
  Write('LeafBox.Held.Name'); WriteLn(' ', LeafBox.Held.Name);
  Write('LeafBox.Add(L)'); LeafBox.Add(L); WriteLn;
  Write('LeafBox.Add(L)'); LeafBox.Add(L); WriteLn;
  Write('LeafBox.Names'); WriteLn(' ', LeafBox.Names);
  Write('LeafBox.Free'); LeafBox.Free; WriteLn;
  Write('MidBox := TBox<IMid>.Create(M)'); MidBox := TBox<IMid>.Create(M); WriteLn;
  Write('MidBox.Show'); WriteLn(' ', MidBox.Show);
  Write('MidBox.Free'); MidBox.Free; WriteLn;
  Write('P := O'); P := O; WriteLn;
  Write('PB.Value := P'); PB.Value := P; WriteLn;
  Write('PB.Get'); WriteLn(' ', PB.Get);
  Write('PC.Value := P'); PC.Value := P; WriteLn;
  Write('PC.Get'); WriteLn(' ', PC.Get);
  Write('TTwo<TImpl>.Both(O)'); WriteLn(' ', TTwo<TImpl>.Both(O));
  Write('TChain<ILeaf>.Both(L)'); WriteLn(' ', TChain<ILeaf>.Both(L));
  Write('PB.Value := nil'); PB.Value := nil; WriteLn;
  Write('PC.Value := nil'); PC.Value := nil; WriteLn;
  Write('P := nil'); P := nil; WriteLn;
  Write('B := nil'); B := nil; WriteLn;
  Write('M := nil'); M := nil; WriteLn;
  Write('L := nil'); L := nil;
end;

begin
  Run;
  WriteLn('done');
end.

(* Output:
L := O [one addref 1]
M := L [one addref 2]
B := L [one addref 3]
TBox<IMid>.Of_(M) one
TBox<ILeaf>.Of_(L) one
TBox<IBase>.Of_(B) one
TBox<TImpl>.Of_(O) one
TMidBox<ILeaf>.Show(L) one 2
TNested<ILeaf>.Show(L) one one 2
TNested<IMid>.Show(M) one one 2
LeafBox := TBox<ILeaf>.Create(L) [one addref 4]
LeafBox.Show one
LeafBox.Held.Name  [one addref 5]one
LeafBox.Add(L) [one addref 6]
LeafBox.Add(L) [one addref 7]
LeafBox.Names  [one addref 8] [one addref 9] [one release 8] [one release 7]one;one;
LeafBox.Freebox destroyed [one release 6] [one release 5] [one release 4]
MidBox := TBox<IMid>.Create(M) [one addref 5]
MidBox.Show one
MidBox.Freebox destroyed [one release 4]
P := O [one addref 5]
PB.Value := P [one addref 6]
PB.Get 4
PC.Value := P [one addref 7]
PC.Get 4
TTwo<TImpl>.Both(O) one 4
TChain<ILeaf>.Both(L) one 2
PB.Value := nil [one release 6]
PC.Value := nil [one release 5]
P := nil [one release 4]
B := nil [one release 3]
M := nil [one release 2]
L := nil [one release 1] [one release 0] [one destroyed]
done
*)
