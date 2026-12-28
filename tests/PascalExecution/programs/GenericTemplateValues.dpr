program GenericTemplateValues;
{ Generic routines with values of their type parameters lowered once, as HNIR templates (TO-DO-PAS "Native Pascal: Values
  of Type Parameters in Generic Routines as Templates"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's
  part 2): locals, value, const, var and out parameters and results of a type parameter, assigned, passed on to other such
  routines, made by Default, given to Exit, SizeOf, Move and FillChar, their addresses taken; a const parameter the caller's
  variable where its type is of 3 or more than 8 bytes, a copy of one of 1, 2, 4 or 8, as dcc64 passes it, seen through its
  address and through the variable changed during the call; a const [Ref] one the caller's variable whatever its type;
  instances of strings, interfaces, managed records, dynamic arrays and variants, which hold what is counted; a routine
  named as a procedural value; generic routines of a unit, of a class and of a record. dcc64 37.0's output. Written for
  these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TPair = record A, B: Word; end;
  TTrio = record A, B, C: Integer; end;
  TTriple = array[0..2] of Integer;
  TColor = (Red, Green, Blue);
  TColors = set of TColor;
  TThing = class
    N: Integer;
  end;

  TCounted = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TManaged = record
    N: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [Ref] Src: TManaged);
  end;

  TG = class
    class function Pick<T>(First: Boolean; const A, B: T): T; static;
    class procedure Swap<T>(var A, B: T); static;
    class function Same<T>(const A: T): T; static;
    class function Kept<T>(A: T): T; static;
    class procedure Fetch<T>(const A: T; out B: T); static;
    class function Blank<T>: T; static;
    class function Early<T>(First: Boolean; const A, B: T): T; static;
    class function Size<T>(const A: T): Integer; static;
    class procedure Clear<T>(var A: T); static;
    class procedure Copy<T>(const A: T; var B: T); static;
    class function Depth<T>(const A: T; N: Integer): T; static;
    class function Ping<T>(const A: T; N: Integer): T; static;
    class function Pong<T>(const A: T; N: Integer): T; static;
    class function Twice<T>: Integer; static;
    class function Look<T>(const X: T; P: Pointer; const V: T): string; static;
    class function LookRef<T>(const [Ref] X: T; P: Pointer): Boolean; static;
    class function Named<T>(const A: T): T; static;
    class function Middle<T>(const A, B, C: T; Which: Integer): T; static;
  end;

  TRec = record
    Factor: Integer;
    function Scaled<T>(const A: T; out B: T): Integer;
  end;

  TKeeper = function(A: Integer): Integer;
  TNamer = function(const A: Integer): Integer;

constructor TCounted.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TCounted.Destroy;
begin
  WriteLn('destroy ', Name);
  inherited;
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.N := 0;
  WriteLn('initialize');
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  WriteLn('finalize ', Dest.N);
end;

class operator TManaged.Assign(var Dest: TManaged; const [Ref] Src: TManaged);
begin
  Dest.N := Src.N + 100;
  WriteLn('assign ', Src.N);
end;

class function TG.Pick<T>(First: Boolean; const A, B: T): T;
begin
  if First then Result := A else Result := B;
end;

class procedure TG.Swap<T>(var A, B: T);
var
  Temp: T;
begin
  Temp := A;
  A := B;
  B := Temp;
end;

class function TG.Same<T>(const A: T): T;
var
  Held: T;
begin
  Held := A;
  Result := Held;
end;

class function TG.Kept<T>(A: T): T;
begin
  Result := Same<T>(A);
end;

class procedure TG.Fetch<T>(const A: T; out B: T);
begin
  B := A;
end;

class function TG.Blank<T>: T;
begin
  Result := Default(T);
end;

class function TG.Early<T>(First: Boolean; const A, B: T): T;
begin
  if First then Exit(A);
  Result := B;
end;

class function TG.Size<T>(const A: T): Integer;
begin
  Result := SizeOf(A) + SizeOf(T);
end;

class procedure TG.Clear<T>(var A: T);
begin
  FillChar(A, SizeOf(T), 0);
end;

class procedure TG.Copy<T>(const A: T; var B: T);
begin
  Move(A, B, SizeOf(T));
end;

class function TG.Depth<T>(const A: T; N: Integer): T;
begin
  if N <= 0 then Result := A else Result := Depth<T>(Pick<T>(True, A, A), N - 1);
end;

class function TG.Ping<T>(const A: T; N: Integer): T;
begin
  if N <= 0 then Result := A else Result := Pong<T>(A, N - 1);
end;

class function TG.Pong<T>(const A: T; N: Integer): T;
begin
  Result := Ping<T>(A, N);
end;

class function TG.Twice<T>: Integer;
var
  X: T;
begin
  X := Blank<T>;
  Result := Size<T>(X) * 2;
end;

class function TG.Look<T>(const X: T; P: Pointer; const V: T): string;
begin
  Result := BoolToStr(Pointer(@X) = P, True);
  Move(V, P^, SizeOf(T));
  Result := Result + ' ' + BoolToStr(CompareMem(@X, @V, SizeOf(T)), True);
end;

class function TG.LookRef<T>(const [Ref] X: T; P: Pointer): Boolean;
begin
  Result := Pointer(@X) = P;
end;

class function TG.Named<T>(const A: T): T;
begin
  Result := A;
end;

function TRec.Scaled<T>(const A: T; out B: T): Integer;
begin
  B := A;
  Result := Factor * SizeOf(T);
end;

class function TG.Middle<T>(const A, B, C: T; Which: Integer): T;
begin
  case Which of
    0: Result := A;
    1: Result := B;
  else
    Result := C;
  end;
end;

function Counted(const S: string): IInterface;
begin
  Result := TCounted.Create(S);
end;

var
  I, J, K: Integer;
  D: Double;
  P1, P2: TPair;
  T1, T2: TTrio;
  A1, A2: TTriple;
  C1, C2: TColor;
  S1, S2: TColors;
  O1, O2: TThing;
  SS1, SS2: ShortString;
  Str1, Str2: string;
  Arr1, Arr2: TArray<Integer>;
  M1, M2: TManaged;
  V1: Variant;
  F1, F2: IInterface;
  R: TRec;
  Keeper: TKeeper;
  Namer: TNamer;
begin
  I := 1; J := 2;
  WriteLn(TG.Pick<Integer>(True, I, J), ' ', TG.Pick<Integer>(False, I, J), ' ', TG.Same<Integer>(7), ' ', TG.Kept<Integer>(8), ' ',
    TG.Blank<Integer>, ' ', TG.Early<Integer>(True, I, J), ' ', TG.Early<Integer>(False, I, J), ' ', TG.Size<Integer>(I));
  TG.Swap<Integer>(I, J);
  TG.Fetch<Integer>(40, K);
  WriteLn(I, ' ', J, ' ', K, ' ', TG.Depth<Integer>(5, 3), ' ', TG.Ping<Integer>(6, 4), ' ', TG.Twice<Integer>, ' ', TG.Middle<Integer>(1, 2, 3, 1));
  D := 2.5;
  WriteLn(TG.Same<Double>(D):0:2, ' ', TG.Blank<Double>:0:2, ' ', TG.Size<Double>(D), ' ', TG.Twice<Double>, ' ', TG.Twice<Byte>, ' ',
    TG.Middle<Double>(1.5, D, 3.5, 2):0:2);
  P1.A := 1; P1.B := 2; P2.A := 3; P2.B := 4;
  TG.Swap<TPair>(P1, P2);
  WriteLn(P1.A, P1.B, ' ', P2.A, P2.B, ' ', TG.Pick<TPair>(False, P1, P2).A, ' ', TG.Blank<TPair>.B, ' ', TG.Size<TPair>(P1), ' ', TG.Twice<TPair>);
  T1.A := 1; T1.B := 2; T1.C := 3; T2.A := 4; T2.B := 5; T2.C := 6;
  TG.Swap<TTrio>(T1, T2);
  TG.Fetch<TTrio>(T1, T2);
  WriteLn(T1.A, T1.C, ' ', T2.A, T2.C, ' ', TG.Kept<TTrio>(T1).B, ' ', TG.Depth<TTrio>(T1, 2).C, ' ', TG.Size<TTrio>(T1), ' ', TG.Twice<TTrio>);
  A1[0] := 1; A1[1] := 2; A1[2] := 3;
  TG.Copy<TTriple>(A1, A2);
  TG.Clear<TTriple>(A1);
  WriteLn(A1[0], A1[2], ' ', A2[0], A2[2], ' ', TG.Same<TTriple>(A2)[1], ' ', TG.Size<TTriple>(A2));
  C1 := Green; C2 := Blue;
  S1 := [Red, Blue]; S2 := [Green];
  TG.Swap<TColors>(S1, S2);
  WriteLn(Ord(TG.Pick<TColor>(False, C1, C2)), ' ', Ord(TG.Blank<TColor>), ' ', Green in S1, ' ', Blue in S2, ' ', Red in TG.Same<TColors>(S2));
  O1 := TThing.Create; O1.N := 11;
  O2 := TThing.Create; O2.N := 22;
  TG.Swap<TThing>(O1, O2);
  WriteLn(O1.N, ' ', O2.N, ' ', TG.Pick<TThing>(True, O1, O2).N, ' ', TG.Blank<TThing> = nil, ' ', TG.Middle<TThing>(O1, O2, nil, 1).N);
  SS1 := 'short'; SS2 := 'string';
  TG.Swap<ShortString>(SS1, SS2);
  WriteLn(SS1, ' ', SS2, ' ', TG.Same<ShortString>(SS1), ' ', TG.Size<ShortString>(SS1));
  // A const parameter: the caller's variable at 12 bytes and more, a copy at 1, 2, 4 and 8, as dcc64 passes it.
  I := 5; J := 9;
  WriteLn('Integer ', TG.Look<Integer>(I, @I, J));
  P1.A := 1; P2.A := 7;
  WriteLn('TPair ', TG.Look<TPair>(P1, @P1, P2));
  T1.A := 1; T2.A := 7;
  WriteLn('TTrio ', TG.Look<TTrio>(T1, @T1, T2));
  A1[0] := 1; A2[0] := 7;
  WriteLn('TTriple ', TG.Look<TTriple>(A1, @A1, A2));
  SS1 := 'a'; SS2 := 'b';
  WriteLn('ShortString ', TG.Look<ShortString>(SS1, @SS1, SS2));
  D := 1;
  WriteLn('Double ', TG.Look<Double>(D, @D, 2.0));
  WriteLn('Ref ', TG.LookRef<Integer>(I, @I), ' ', TG.LookRef<TPair>(P1, @P1), ' ', TG.LookRef<TTrio>(T1, @T1));
  // Instances of what holds counted values.
  Str1 := 'one'; Str2 := 'two';
  TG.Swap<string>(Str1, Str2);
  WriteLn(Str1, ' ', Str2, ' ', TG.Pick<string>(True, Str1, Str2), ' ', TG.Kept<string>(Str2), ' ', TG.Blank<string> = '', ' ',
    TG.Early<string>(False, Str1, Str2), ' ', TG.Middle<string>('a', 'b', 'c', 2));
  Arr1 := [1, 2, 3]; Arr2 := [4];
  TG.Swap<TArray<Integer>>(Arr1, Arr2);
  WriteLn(Length(Arr1), ' ', Length(Arr2), ' ', Length(TG.Same<TArray<Integer>>(Arr2)), ' ', Length(TG.Blank<TArray<Integer>>));
  V1 := 'variant';
  WriteLn(TG.Same<Variant>(V1), ' ', TG.Kept<Variant>(42));
  F1 := Counted('first');
  F2 := Counted('second');
  TG.Swap<IInterface>(F1, F2);
  WriteLn((TG.Same<IInterface>(F1) as TObject).ClassName, ' ', (TG.Kept<IInterface>(F2) as TCounted).Name);
  F1 := nil;
  WriteLn('after first');
  F2 := nil;
  WriteLn('after second');
  M1.N := 1;
  M2.N := 2;
  WriteLn('managed');
  TG.Swap<TManaged>(M1, M2);
  WriteLn(M1.N, ' ', M2.N);
  WriteLn(TG.Same<TManaged>(M1).N);
  // A record's generic method, a routine named as a procedural value.
  R.Factor := 3;
  WriteLn(R.Scaled<Integer>(5, I), ' ', I, ' ', R.Scaled<TTrio>(T1, T2), ' ', T2.A);
  Keeper := TG.Kept<Integer>;
  Namer := TG.Named<Integer>;
  WriteLn(Keeper(2), ' ', Namer(3), ' ', TG.Named<Integer>(4));
  O1.Free;
  O2.Free;
end.

(* Output:
initialize
initialize
1 2 7 8 0 1 2 8
2 1 40 5 6 16 2
2.50 0.00 16 32 4 3.50
34 12 1 0 8 16
46 46 5 6 24 48
00 13 2 24
2 0 TRUE TRUE TRUE
22 11 22 TRUE 11
string short string 512
Integer False False
TPair False False
TTrio True True
TTriple True True
ShortString True True
Double False False
Ref TRUE TRUE TRUE
two one two one TRUE one c
1 3 3 0
variant 42
TCounted first
after first
after second
managed
initialize
assign 1
assign 2
assign 101
finalize 101
102 201
initialize
initialize
assign 102
assign 202
finalize 202
302
finalize 302
12 5 36 7
2 3 4
destroy second
destroy first
finalize 102
finalize 201
*)
