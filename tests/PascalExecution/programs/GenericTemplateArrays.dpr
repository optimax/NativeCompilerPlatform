program GenericTemplateArrays;
{ Generic routines lowered once, as HNIR templates, whose values are of types made of a type parameter (TO-DO-PAS "Native
  Pascal: Values of Types Made of a Type Parameter in Generic Routines as Templates"; Documents/architecture/
  generics-v1-draft.md, section 12.11, item 2's part 2): dynamic arrays (TArray<T>, array of T) made, filled, grown, copied,
  joined, built by an array constructor, compared with nil, gone over by for-in, given on to open arrays and returned; open
  arrays of T read, written, reversed in place and copied on entry; pointers to T (^T) read and written, typed addresses
  under the T+ switch. Plain type arguments (Integer, Double, records of 8 and 12 bytes, a class, an enumeration and its subrange, a
  distinct Integer, ByteBool, Currency, Real48, a short string, sets of 8 and 48 elements, a class reference, a pointer) go
  through the templates; a string, a managed record whose operators write lines and a class's objects freed through an open
  array, through the frontend's instances or the templates as they take them. dcc64 37.0's output, at -O0 and -O2. Written
  for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TPair = record A, B: Integer; end;
  TTrio = record A, B, C: Integer; end;
  TColor = (Red, Green, Blue);
  TShade = Green..Blue;
  TCount = type Integer;
  TSmall = set of 0..7;
  TBig = set of 0..47;
  TName = string[10];

  TThing = class
    N: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
  end;
  TThingClass = class of TThing;

  TManaged = record
    N: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [Ref] Src: TManaged);
  end;

  TU = class
    class function Count<T>(const A: TArray<T>): Integer; static;
    class function First<T>(const A: TArray<T>): T; static;
    class procedure Fill<T>(var A: TArray<T>; N: Integer; const X: T); static;
    class function Make<T>(const X, Y: T): TArray<T>; static;
    class function Last<T>(const Values: array of T): T; static;
    class function Len<T>(const Values: array of T): Integer; static;
    class procedure Reverse<T>(var Values: array of T); static;
    class function Peek<T>(P: Pointer): T; static;
    class procedure Poke<T>(var X: T; const Y: T); static;
    class function Total<T>(const A: TArray<T>; const Values: array of T): Integer; static;
    class function Copied<T>(const A: TArray<T>): TArray<T>; static;
    class function Joined<T>(const A, B: TArray<T>): TArray<T>; static;
    class function Visit<T>(const A: TArray<T>): Integer; static;
    class function Empty<T>(var A: TArray<T>): Boolean; static;
    class function At<T>(const A: TArray<T>; P: Pointer): Boolean; static;
    class function ValueLast<T>(Values: array of T): T; static;
    class function Second<T>(A: TArray<T>): T; static;
    class function Swapped<T>(const A: TArray<T>): TArray<T>; static;
    class function Addressed<T>(var X: T): Boolean; static;
    class function Exited<T>(const A: TArray<T>): TArray<T>; static;
    class function Nils<T>(P: Pointer): string; static;
    class procedure FreeAll<T: class>(const A: array of T); static;
    class function Built<T>(const X: T): TArray<T>; static;
    class function Twice<T>(const A: TArray<T>): Integer; static;
    class function Cut<T>(const A: TArray<T>): Integer; static;
  end;

constructor TThing.Create(AN: Integer);
begin
  N := AN;
end;

destructor TThing.Destroy;
begin
  WriteLn('destroy ', N);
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
  WriteLn('assign ', Src.N);
  Dest.N := Src.N + 1;
end;

class function TU.Count<T>(const A: TArray<T>): Integer;
begin
  Result := Length(A);
end;

class function TU.First<T>(const A: TArray<T>): T;
begin
  if Length(A) > 0 then Result := A[0] else Result := Default(T);
end;

class procedure TU.Fill<T>(var A: TArray<T>; N: Integer; const X: T);
var
  I: Integer;
begin
  SetLength(A, N);
  for I := 0 to High(A) do
    A[I] := X;
end;

class function TU.Make<T>(const X, Y: T): TArray<T>;
begin
  SetLength(Result, 2);
  Result[0] := X;
  Result[1] := Y;
end;

class function TU.Last<T>(const Values: array of T): T;
begin
  Result := Values[High(Values)];
end;

class function TU.Len<T>(const Values: array of T): Integer;
begin
  Result := Length(Values);
end;

class procedure TU.Reverse<T>(var Values: array of T);
var
  I, J: Integer;
  Temp: T;
begin
  I := Low(Values);
  J := High(Values);
  while I < J do
  begin
    Temp := Values[I];
    Values[I] := Values[J];
    Values[J] := Temp;
    Inc(I);
    Dec(J);
  end;
end;

class function TU.Peek<T>(P: Pointer): T;
var
  Q: ^T;
begin
  Q := P;
  Result := Q^;
end;

class procedure TU.Poke<T>(var X: T; const Y: T);
var
  Q: ^T;
begin
  Q := @X;
  Q^ := Y;
end;

class function TU.Total<T>(const A: TArray<T>; const Values: array of T): Integer;
begin
  Result := Count<T>(A) * 100 + Len<T>(Values) * 10 + Len<T>(A);
end;

class function TU.Copied<T>(const A: TArray<T>): TArray<T>;
begin
  Result := Copy(A);
end;

class function TU.Joined<T>(const A, B: TArray<T>): TArray<T>;
begin
  Result := A + B;
end;

class function TU.Visit<T>(const A: TArray<T>): Integer;
var
  X: T;
begin
  Result := 0;
  for X in A do Inc(Result);
end;

class function TU.Empty<T>(var A: TArray<T>): Boolean;
begin
  Result := A = nil;
  A := nil;
end;

class function TU.At<T>(const A: TArray<T>; P: Pointer): Boolean;
begin
  Result := Pointer(@A[0]) = P;
end;

class function TU.ValueLast<T>(Values: array of T): T;
begin
  Values[0] := Values[High(Values)];
  Result := Values[0];
end;

class function TU.Second<T>(A: TArray<T>): T;
begin
  Result := A[1];
end;

class function TU.Swapped<T>(const A: TArray<T>): TArray<T>;
begin
  Result := Copy(A);
  Reverse<T>(Result);
end;

{$T+}
class function TU.Addressed<T>(var X: T): Boolean;
var
  P: ^T;
begin
  P := @X;
  Result := Assigned(P) and (P <> nil) and (Pointer(P) = Pointer(@X));
end;
{$T-}

class function TU.Exited<T>(const A: TArray<T>): TArray<T>;
begin
  if Length(A) = 0 then Exit(nil);
  Exit(A);
end;

class function TU.Nils<T>(P: Pointer): string;
var
  A: TArray<T>;
  Q: ^T;
begin
  Q := P;
  Result := BoolToStr(A = nil, True) + ' ' + BoolToStr(Assigned(A), True) + ' ' + BoolToStr(Q = nil, True);
end;

class procedure TU.FreeAll<T>(const A: array of T);
var
  I: Integer;
begin
  for I := High(A) downto 0 do
    A[I].Free;
end;

class function TU.Built<T>(const X: T): TArray<T>;
begin
  Result := [X, X, X];
end;

class function TU.Twice<T>(const A: TArray<T>): Integer;
begin
  Result := Count<T>(A + A);
end;

class function TU.Cut<T>(const A: TArray<T>): Integer;
var
  B: array of T;
begin
  B := A;
  Result := Length(B) + Length(Copy(B, 1, 1));
end;

var
  AI, BI: TArray<Integer>;
  AD: TArray<Double>;
  AP: TArray<TPair>;
  AT: TArray<TTrio>;
  AO: TArray<TThing>;
  AC: TArray<TColor>;
  ASh: TArray<TShade>;
  ACn: TArray<TCount>;
  AB: TArray<ByteBool>;
  ACu: TArray<Currency>;
  AR: TArray<Real48>;
  AN: TArray<TName>;
  ASet: TArray<TSmall>;
  ABig: TArray<TBig>;
  AK: TArray<TThingClass>;
  APt: TArray<PInteger>;
  AStr: TArray<string>;
  AM: TArray<TManaged>;
  P1, P2: TPair;
  T1: TTrio;
  I: Integer;
  D: Double;
  O1, O2: TThing;
  IA: array[0..3] of Integer;
  S: string;
  M1, M2: TManaged;
  Cu: Currency;
  R: Real48;
  Nm: TName;
  Bg: TBig;
begin
  // Integers.
  AI := [1, 2, 3];
  BI := [4, 5];
  WriteLn(TU.Count<Integer>(AI), ' ', TU.First<Integer>(AI), ' ', TU.Last<Integer>(AI), ' ', TU.Len<Integer>([7, 8, 9, 10]));
  TU.Fill<Integer>(BI, 3, 9);
  WriteLn(Length(BI), ' ', BI[0], ' ', BI[2]);
  AI := TU.Make<Integer>(11, 12);
  WriteLn(Length(AI), ' ', AI[0], ' ', AI[1]);
  IA[0] := 1; IA[1] := 2; IA[2] := 3; IA[3] := 4;
  TU.Reverse<Integer>(IA);
  WriteLn(IA[0], IA[1], IA[2], IA[3]);
  TU.Reverse<Integer>(AI);
  WriteLn(AI[0], ' ', AI[1]);
  I := 42;
  WriteLn(TU.Peek<Integer>(@I));
  TU.Poke<Integer>(I, 43);
  WriteLn(I);
  WriteLn(TU.Total<Integer>(AI, [1, 2, 3]));
  BI := TU.Copied<Integer>(AI);
  BI[0] := 99;
  WriteLn(AI[0], ' ', BI[0]);
  BI := TU.Joined<Integer>(AI, BI);
  WriteLn(Length(BI), ' ', BI[3]);
  WriteLn(TU.Visit<Integer>(BI));
  WriteLn(TU.Empty<Integer>(BI), ' ', Length(BI), ' ', TU.Empty<Integer>(BI));
  WriteLn(TU.At<Integer>(AI, @AI[0]));
  WriteLn(TU.ValueLast<Integer>(IA), ' ', IA[0]);
  WriteLn(TU.Second<Integer>(AI));
  // Doubles, records of 8 and 12 bytes, a class.
  AD := TU.Make<Double>(1.5, 2.5);
  D := TU.First<Double>(AD);
  WriteLn(D:0:2, ' ', TU.Last<Double>(AD):0:2, ' ', TU.Count<Double>(AD));
  P1.A := 1; P1.B := 2; P2.A := 3; P2.B := 4;
  AP := TU.Make<TPair>(P1, P2);
  TU.Reverse<TPair>(AP);
  WriteLn(AP[0].A, ' ', AP[1].B, ' ', TU.First<TPair>(AP).B, ' ', TU.Last<TPair>([P1, P2, P1]).A);
  T1.A := 5; T1.B := 6; T1.C := 7;
  TU.Fill<TTrio>(AT, 2, T1);
  WriteLn(Length(AT), ' ', AT[1].C, ' ', TU.Peek<TTrio>(@T1).B, ' ', TU.Visit<TTrio>(AT));
  T1.C := 70;
  TU.Poke<TTrio>(AT[0], T1);
  WriteLn(AT[0].C, ' ', AT[1].C, ' ', TU.Joined<TTrio>(AT, AT)[3].C);
  O1 := TThing.Create(1);
  O2 := TThing.Create(2);
  AO := TU.Make<TThing>(O1, O2);
  WriteLn(TU.First<TThing>(AO).N, ' ', TU.Last<TThing>(AO).N, ' ', TU.Count<TThing>(TU.Copied<TThing>(AO)));
  TU.FreeAll<TThing>(AO);
  // Ordinals, reals, a short string, sets, a class reference, a pointer.
  AC := TU.Make<TColor>(Red, Blue);
  WriteLn(Ord(AC[0]), Ord(AC[1]), ' ', Ord(TU.Last<TColor>(AC)), ' ', Ord(TU.Swapped<TColor>(AC)[0]));
  ASh := TU.Make<TShade>(Green, Blue);
  WriteLn(Ord(TU.Last<TShade>(ASh)), ' ', TU.Count<TShade>(ASh));
  ACn := TU.Make<TCount>(5, 6);
  WriteLn(TU.Last<TCount>(ACn), ' ', TU.Swapped<TCount>(ACn)[0], ' ', TU.Twice<TCount>(ACn));
  AB := TU.Make<ByteBool>(False, True);
  WriteLn(TU.Last<ByteBool>(AB), ' ', TU.Swapped<ByteBool>(AB)[1]);
  Cu := 1.25;
  ACu := TU.Make<Currency>(Cu, 2.5);
  WriteLn(CurrToStr(TU.Last<Currency>(ACu)), ' ', CurrToStr(TU.Swapped<Currency>(ACu)[1]));
  R := 3.5;
  AR := TU.Make<Real48>(R, R);
  WriteLn(TU.Last<Real48>(AR):0:1, ' ', TU.Count<Real48>(AR));
  Nm := 'abc';
  AN := TU.Make<TName>(Nm, 'de');
  WriteLn(TU.Last<TName>(AN), ' ', TU.Swapped<TName>(AN)[1], ' ', TU.Built<TName>(Nm)[2]);
  ASet := TU.Make<TSmall>([1, 2], [3]);
  WriteLn(3 in TU.Last<TSmall>(ASet), ' ', TU.Cut<TSmall>(ASet));
  Bg := [40, 41];
  ABig := TU.Make<TBig>(Bg, [1]);
  WriteLn(41 in TU.Swapped<TBig>(ABig)[1], ' ', TU.Count<TBig>(ABig));
  AK := TU.Make<TThingClass>(TThing, nil);
  WriteLn(TU.Swapped<TThingClass>(AK)[1].ClassName);
  I := 7;
  APt := TU.Make<PInteger>(@I, nil);
  WriteLn(TU.Swapped<PInteger>(APt)[1]^);
  WriteLn(TU.Addressed<Integer>(I), ' ', TU.Addressed<TName>(Nm), ' ', TU.Addressed<Real48>(R));
  WriteLn(TU.Count<Integer>(TU.Exited<Integer>(nil)), ' ', TU.Count<Integer>(TU.Exited<Integer>([1, 2])));
  WriteLn(TU.Nils<Integer>(nil), ' ', TU.Nils<TName>(@Nm));
  // A string and a managed record.
  AStr := TU.Make<string>('x', 'y');
  S := TU.Last<string>(AStr);
  WriteLn(S, ' ', TU.Swapped<string>(AStr)[0], ' ', TU.Built<string>('z')[1], ' ', TU.Twice<string>(AStr), ' ', TU.Cut<string>(AStr));
  WriteLn(TU.Addressed<string>(S), ' ', TU.Nils<string>(@S));
  WriteLn('managed');
  M1.N := 1;
  M2.N := 10;
  AM := TU.Make<TManaged>(M1, M2);
  WriteLn(AM[0].N, ' ', AM[1].N);
  WriteLn(TU.Last<TManaged>(AM).N);
  AM := nil;
  WriteLn('end');
end.

(* Output:
initialize
initialize
3 1 3 4
3 9 9
2 11 12
4321
12 11
42
43
232
12 99
4 11
4
FALSE 0 TRUE
TRUE
1 4
11
1.50 2.50 2
3 2 4 1
2 7 6 2
70 7 7
1 2 2
destroy 2
destroy 1
02 2 2
2 2
6 6 4
TRUE FALSE
2.5 1.25
3.5 2
de abc abc
TRUE 3
TRUE 2
TThing
7
TRUE TRUE TRUE
0 2
True False True True False False
y y z 4 3
TRUE True False False
managed
initialize
initialize
assign 1
assign 10
2 11
initialize
assign 11
12
finalize 12
end
finalize 2
finalize 11
finalize 1
finalize 10
*)
