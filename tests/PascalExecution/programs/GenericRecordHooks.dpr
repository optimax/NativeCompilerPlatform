program GenericRecordHooks;
{ Generic records whose values need value hooks, whose struct npas lowers once as a template naming its hooks as templates of
  its type parameters (TO-DO-PAS "Native Pascal: Generic Records' Value Hooks and Their Other Kinds as Templates";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3): records of fields of a type parameter at
  arguments whose release runs code (an interface counting its references and naming its destruction, a managed record writing
  its operators' lines, a variant, a string, a dynamic array of interfaces), records with a closed managed field or a closed
  interface beside a type parameter's, and a record with Initialize and Finalize operators without parameters; their values as
  locals, assigned, given to value, const and var parameters, returned, made by Default, held in dynamic and static arrays,
  grown, copied and cleared, in a class's field and a generic class's, ended in Delphi's order (a record's fields from the
  last); their methods, through a generic routine's template; a const parameter's address at instances where dcc64 37.0 and
  npas pass alike. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Defaults;

type
  INamed = interface
    ['{6A0C2F11-7B41-4C2E-9D3A-1F2E3D4C5B6A}']
    function Name: string;
  end;

  TNamed = class(TInterfacedObject, INamed)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;

  TLogged = record
    N: Integer;
    class operator Initialize(out Dest: TLogged);
    class operator Finalize(var Dest: TLogged);
    class operator Assign(var Dest: TLogged; const [ref] Src: TLogged);
  end;

  TBox<T> = record
    V: T;
  end;

  TDuo<T> = record
    A, B: T;
    procedure Swap;
    function First: T;
  end;

  TTagged<T> = record
    Tag: TLogged;
    V: T;
  end;

  TWithIntf<T> = record
    I: INamed;
    V: T;
    N: Integer;
  end;

  TCounter<T> = record
    Count: Integer;
    Item: T;
    class operator Initialize;
    class operator Finalize;
  end;

  TCell<T> = record
    Value: T;
    Id: Integer;
    class operator Initialize(out Dest: TCell<T>);
    class operator Finalize(var Dest: TCell<T>);
    class operator Assign(var Dest: TCell<T>; const [ref] Src: TCell<T>);
    function Text: string;
  end;

  TKeeper = class
    Item: TDuo<TLogged>;
    Named: TDuo<INamed>;
    Cell: TCell<string>;
  end;

  TSlot<T> = class
    Box: TBox<T>;
    procedure Put(const X: T);
  end;

  TU = class
    class procedure Swap<T>(var L, R: T); static;
    class function Same<T>(const X: T; P: Pointer): Boolean; static;
    class function Compare<T>(const L, R: T): Integer; static;
  end;

var
  Serial: Integer;
  Seen: Pointer;

constructor TNamed.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNamed.Destroy;
begin
  WriteLn('  destroy ', FName);
  inherited;
end;

function TNamed.Name: string;
begin
  Result := FName;
end;

class operator TLogged.Initialize(out Dest: TLogged);
begin
  Inc(Serial);
  Dest.N := Serial;
  WriteLn('  init ', Dest.N);
end;

class operator TLogged.Finalize(var Dest: TLogged);
begin
  WriteLn('  fin ', Dest.N);
end;

class operator TLogged.Assign(var Dest: TLogged; const [ref] Src: TLogged);
begin
  WriteLn('  assign ', Src.N, ' to ', Dest.N);
end;

procedure TDuo<T>.Swap;
var
  X: T;
begin
  X := A;
  A := B;
  B := X;
end;

function TDuo<T>.First: T;
begin
  Result := A;
end;

class operator TCounter<T>.Initialize;
begin
  Inc(Serial);
  Count := Serial;
  Item := Default(T);
  WriteLn('  counter init ', Count);
end;

class operator TCounter<T>.Finalize;
begin
  WriteLn('  counter fin ', Count);
end;

class operator TCell<T>.Initialize(out Dest: TCell<T>);
begin
  Inc(Serial);
  Dest.Id := Serial;
  WriteLn('  cell init ', Dest.Id);
end;

class operator TCell<T>.Finalize(var Dest: TCell<T>);
begin
  WriteLn('  cell fin ', Dest.Id);
end;

class operator TCell<T>.Assign(var Dest: TCell<T>; const [ref] Src: TCell<T>);
begin
  WriteLn('  cell assign ', Src.Id, ' to ', Dest.Id);
  Dest.Value := Src.Value;
end;

function TCell<T>.Text: string;
begin
  Result := IntToStr(Self.Id);
end;

procedure TSlot<T>.Put(const X: T);
begin
  Box.V := X;
end;

class procedure TU.Swap<T>(var L, R: T);
var
  X: T;
begin
  X := L;
  L := R;
  R := X;
end;

class function TU.Same<T>(const X: T; P: Pointer): Boolean;
begin
  Result := Pointer(@X) = P;
end;

class function TU.Compare<T>(const L, R: T): Integer;
begin
  Seen := @L;
  Result := 0;
end;

procedure TakeValue(D: TDuo<TLogged>);
begin
  WriteLn('  value ', D.A.N, ' ', D.B.N);
end;

procedure TakeConst(const D: TDuo<TLogged>);
begin
  WriteLn('  const ', D.A.N, ' ', D.B.N);
end;

procedure TakeVar(var D: TDuo<INamed>);
begin
  D.Swap;
end;

function MakeDuo(const L, R: string): TDuo<INamed>;
begin
  Result.A := TNamed.Create(L);
  Result.B := TNamed.Create(R);
end;

procedure Locals;
var
  D, E: TDuo<TLogged>;
begin
  WriteLn('locals');
  D := E;
  TakeValue(D);
  TakeConst(D);
  D.Swap;
  WriteLn('locals end');
end;

procedure Interfaces;
var
  D: TDuo<INamed>;
  B: TBox<INamed>;
begin
  WriteLn('interfaces');
  D := MakeDuo('a', 'b');
  TakeVar(D);
  WriteLn('  ', D.A.Name, D.B.Name, ' ', D.First.Name);
  B.V := D.A;
  D := Default(TDuo<INamed>);
  WriteLn('  box ', B.V.Name);
  D := MakeDuo('c', 'd');
  WriteLn('interfaces end');
end;

procedure Arrays;
var
  A: TArray<TDuo<TLogged>>;
  C: TArray<TDuo<TLogged>>;
  S: array[0..1] of TBox<TLogged>;
  N: array of TDuo<INamed>;
begin
  WriteLn('arrays');
  SetLength(A, 2);
  C := Copy(A);
  SetLength(C, 3);
  A[0] := A[1];
  S[0] := S[1];
  SetLength(N, 2);
  N[0] := MakeDuo('e', 'f');
  N[1] := MakeDuo('g', 'h');
  WriteLn('  cleared');
  N := nil;
  A := nil;
  WriteLn('arrays end');
end;

procedure Mixed;
var
  T: TTagged<INamed>;
  W: TWithIntf<TLogged>;
  V: TBox<Variant>;
  S: TDuo<string>;
  Q: TBox<TArray<INamed>>;
  X, Y: TTagged<string>;
begin
  WriteLn('mixed');
  T.V := TNamed.Create('t');
  W.I := TNamed.Create('w');
  V.V := 'variant';
  S.A := 'x';
  S.B := 'y';
  S.Swap;
  Q.V := [TNamed.Create('q1'), TNamed.Create('q2')];
  X.V := 'str';
  Y := X;
  WriteLn('  ', T.V.Name, ' ', W.I.Name, ' ', W.V.N, ' ', string(V.V), ' ', S.A, S.B, ' ', Length(Q.V), ' ', Y.V);
  WriteLn('mixed end');
end;

procedure Counters;
var
  I: TCounter<Integer>;
  S: TCounter<string>;
  N: TCounter<INamed>;
begin
  WriteLn('counters');
  S.Item := 'abc';
  N.Item := TNamed.Create('n');
  WriteLn('  ', I.Count, ' ', S.Count, ' ', N.Count, ' ', S.Item, ' ', N.Item.Name);
  WriteLn('counters end');
end;

procedure Cells;
var
  I, J: TCell<Integer>;
  S: TCell<string>;
  N: TCell<INamed>;
  L: TCell<TLogged>;
  A: TArray<TCell<Integer>>;
begin
  WriteLn('cells');
  I.Value := 7;
  J := I;
  S.Value := 'cell';
  N.Value := TNamed.Create('cn');
  SetLength(A, 1);
  A[0] := J;
  WriteLn('  ', I.Text, ' ', J.Value, ' ', S.Value, ' ', N.Value.Name, ' ', L.Value.N, ' ', A[0].Value);
  A := nil;
  WriteLn('cells end');
end;

procedure Objects;
var
  K: TKeeper;
  L: TSlot<TLogged>;
  M: TSlot<INamed>;
  G: TLogged;
begin
  WriteLn('objects');
  K := TKeeper.Create;
  K.Named.A := TNamed.Create('ka');
  K.Named.B := TNamed.Create('kb');
  K.Free;
  L := TSlot<TLogged>.Create;
  L.Put(G);
  L.Free;
  M := TSlot<INamed>.Create;
  M.Put(TNamed.Create('m'));
  M.Free;
  WriteLn('objects end');
end;

procedure Generic;
var
  P, Q: TDuo<TLogged>;
begin
  WriteLn('generic');
  TU.Swap<TDuo<TLogged>>(P, Q);
  WriteLn('generic end');
end;

procedure Passing;
var
  C: TComparison<TDuo<Integer>>;
  D8: TDuo<Integer>;
  BS: TBox<string>;
  BL: TBox<TLogged>;
  D16: TDuo<Int64>;
  CS: TComparison<TBox<string>>;
begin
  WriteLn('passing');
  C := TU.Compare<TDuo<Integer>>;
  C(D8, D8);
  WriteLn('  ', TU.Same<TDuo<Integer>>(D8, @D8), ' ', Seen = @D8);
  CS := TU.Compare<TBox<string>>;
  CS(BS, BS);
  WriteLn('  ', TU.Same<TBox<string>>(BS, @BS), ' ', Seen = @BS);
  WriteLn('  ', TU.Same<TBox<TLogged>>(BL, @BL), ' ', TU.Same<TDuo<Int64>>(D16, @D16));
  WriteLn('passing end');
end;

begin
  Locals;
  Interfaces;
  Arrays;
  Mixed;
  Counters;
  Cells;
  Objects;
  Generic;
  Passing;
  WriteLn('done');
end.

(* Output:
  init 1
  init 2
  init 3
  init 4
locals
  assign 3 to 1
  assign 4 to 2
  init 5
  init 6
  assign 1 to 5
  assign 2 to 6
  value 5 6
  fin 6
  fin 5
  const 1 2
  init 7
  assign 1 to 7
  assign 2 to 1
  assign 7 to 2
  fin 7
locals end
  fin 4
  fin 3
  fin 2
  fin 1
interfaces
  ba b
  destroy a
  box b
interfaces end
  destroy b
  destroy d
  destroy c
  init 8
  init 9
arrays
  init 10
  init 11
  init 12
  init 13
  assign 10 to 0
  assign 11 to 0
  assign 12 to 0
  assign 13 to 0
  init 14
  init 15
  assign 12 to 10
  assign 13 to 11
  assign 9 to 8
  cleared
  fin 11
  fin 10
  fin 13
  fin 12
arrays end
  fin 8
  fin 9
  destroy h
  destroy g
  destroy f
  destroy e
  fin 0
  fin 0
  fin 0
  fin 0
  fin 15
  fin 14
  init 16
  init 17
  init 18
  init 19
mixed
  assign 18 to 19
  t w 17 variant yx 2 str
mixed end
  fin 19
  fin 18
  fin 17
  destroy w
  destroy t
  fin 16
  destroy q1
  destroy q2
  counter init 20
  counter init 21
  counter init 22
counters
  20 21 22 abc n
counters end
  counter fin 22
  destroy n
  counter fin 21
  counter fin 20
  cell init 23
  cell init 24
  cell init 25
  cell init 26
  init 27
  cell init 28
cells
  cell assign 23 to 24
  cell init 29
  cell assign 24 to 29
  23 7 cell cn 27 7
  cell fin 29
cells end
  cell fin 28
  fin 27
  cell fin 26
  destroy cn
  cell fin 25
  cell fin 24
  cell fin 23
  init 30
objects
  init 31
  init 32
  cell init 33
  cell fin 33
  destroy kb
  destroy ka
  fin 32
  fin 31
  init 34
  assign 30 to 34
  fin 34
  destroy m
objects end
  fin 30
  init 35
  init 36
  init 37
  init 38
generic
  init 39
  init 40
  assign 35 to 39
  assign 36 to 40
  assign 37 to 35
  assign 38 to 36
  assign 39 to 37
  assign 40 to 38
  fin 40
  fin 39
generic end
  fin 38
  fin 37
  fin 36
  fin 35
  init 41
passing
  TRUE TRUE
  TRUE TRUE
  TRUE TRUE
passing end
  fin 41
done
*)
