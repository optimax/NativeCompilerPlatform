program GenericRecordLastForms;
{ Generic records' last forms, which npas lowers once as templates (TO-DO-PAS "Native Pascal: Generic Records' Last Methods,
  Variant Parts and Nested Generics as Templates"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3):
  generic methods giving and taking another instance of their record (Paired<U>: TDuo<U>, a local of it, a const parameter of
  it), at an Integer, a Double and a string, and at a record whose values run code and a Byte, which npas keeps specialized; T(Self)
  through a class operator Explicit given to a generic routine's const and value parameters and to the record's own method,
  at an Integer, a string and a managed record; an enumeration and a set declared in the record, held in its fields and used by
  its methods (a typecast, Low, High, Include, in, a set's product, case), at an Integer, a string and a managed record; fields of
  other generic records' instances at the record's type parameter, one of them managed, reached by the record's methods, copied,
  at an Integer, a string and a managed record, their hooks' order; class variables named on the record's own type in its
  methods (TCnt<T>.Count, a class variable of the type parameter and of a string), each instance's its own. dcc64 37.0's output.
  Left out: a method of TDuo<string> giving TDuo<Integer>, which dcc64 37.0 ends with an access violation at run time; a for loop
  over the record's own enumeration, which dcc64 37.0 refuses in a generic method (E2032); and TypeInfo of that enumeration in
  the record's method, which npas refuses (NCP0042) with or without templates. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TLogged = record
    N: Integer;
    class operator Initialize(out Dest: TLogged);
    class operator Finalize(var Dest: TLogged);
    class operator Assign(var Dest: TLogged; const [Ref] Src: TLogged);
  end;

  TU = class
    class procedure Put<T>(const X: T); static;
    class procedure Take<T>(X: T); static;
  end;

  TDuo<T> = record
    A, B: T;
    function Paired<U>(const X: U): TDuo<U>;
    function Twin<U>(const X, Y: U): TDuo<U>;
    function Joined<U>(const D: TDuo<U>): Integer;
    function Swapped: TDuo<T>;
  end;

  TCast<T> = record
    A: T;
    class operator Explicit(const D: TCast<T>): T;
    procedure Show;
    procedure Keep(const X: T);
    procedure Both;
  end;

  TNest<T> = record
  type
    TKind = (kA, kB, kC);
    TKinds = set of TKind;
  var
    A: T;
    K: TKind;
    S: TKinds;
    procedure SetKind(N: Integer);
    function Kind: TKind;
    function Count: Integer;
    procedure Put(const X: T; Which: TKind);
  end;

  TBox<T> = record
    V: T;
  end;

  TWatched<T> = record
    W: T;
    class operator Initialize(out Dest: TWatched<T>);
    class operator Finalize(var Dest: TWatched<T>);
  end;

  TOuterBox<T> = record
    Tag: Integer;
    Inner: TBox<T>;
    Seen: TWatched<T>;
    function Get: T;
    procedure Put(const X: T);
    function Tagged: Integer;
  end;

  TCnt<T> = record
    Item: T;
    class var Count: Integer;
    class var Last: T;
    class var Name: string;
    procedure Keep(const X: T);
    function Total: Integer;
    class function Named: string; static;
    class procedure Reset; static;
  end;

class operator TLogged.Initialize(out Dest: TLogged);
begin
  Dest.N := 0;
  Write('I ');
end;

class operator TLogged.Finalize(var Dest: TLogged);
begin
  Write('F', Dest.N, ' ');
end;

class operator TLogged.Assign(var Dest: TLogged; const [Ref] Src: TLogged);
begin
  Dest.N := Src.N + 100;
  Write('A', Dest.N, ' ');
end;

class procedure TU.Put<T>(const X: T);
begin
  Write('put', SizeOf(X), ' ');
end;

class procedure TU.Take<T>(X: T);
begin
  Write('take', SizeOf(X), ' ');
end;

function TDuo<T>.Paired<U>(const X: U): TDuo<U>;
begin
  Result.A := X;
  Result.B := X;
end;

function TDuo<T>.Twin<U>(const X, Y: U): TDuo<U>;
var
  R: TDuo<U>;
begin
  R.A := X;
  R.B := Y;
  Result := R;
end;

function TDuo<T>.Joined<U>(const D: TDuo<U>): Integer;
begin
  Result := SizeOf(D.A) * 10 + SizeOf(A);
end;

function TDuo<T>.Swapped: TDuo<T>;
begin
  Result.A := B;
  Result.B := A;
end;

class operator TCast<T>.Explicit(const D: TCast<T>): T;
begin
  Result := D.A;
end;

procedure TCast<T>.Show;
begin
  TU.Put<T>(T(Self));
  Write('| ');
end;

procedure TCast<T>.Keep(const X: T);
begin
  Write('keep', SizeOf(X), ' ');
end;

procedure TCast<T>.Both;
begin
  Keep(T(Self));
  Write('| ');
  TU.Take<T>(T(Self));
  Write('| ');
end;

procedure TNest<T>.SetKind(N: Integer);
begin
  K := TKind(N);
  Include(S, K);
end;

function TNest<T>.Kind: TKind;
begin
  Result := K;
end;

function TNest<T>.Count: Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := Ord(Low(TKind)) to Ord(High(TKind)) do
    if TKind(I) in S then
      Inc(Result);
  if S * [kA, kC] <> [] then
    Inc(Result, 10);
end;

procedure TNest<T>.Put(const X: T; Which: TKind);
begin
  A := X;
  K := Which;
  case Which of
    kA: Write('a ');
    kB: Write('b ');
  else
    Write('c ');
  end;
end;

class operator TWatched<T>.Initialize(out Dest: TWatched<T>);
begin
  Write('wi', SizeOf(T), ' ');
end;

class operator TWatched<T>.Finalize(var Dest: TWatched<T>);
begin
  Write('wf', SizeOf(T), ' ');
end;

function TOuterBox<T>.Get: T;
begin
  Result := Inner.V;
end;

procedure TOuterBox<T>.Put(const X: T);
begin
  Inner.V := X;
  Self.Seen.W := X;
  Inc(Tag);
end;

function TOuterBox<T>.Tagged: Integer;
begin
  Result := Tag * 100 + SizeOf(Inner) + SizeOf(Seen);
end;

procedure TCnt<T>.Keep(const X: T);
begin
  Item := X;
  Inc(TCnt<T>.Count);
  TCnt<T>.Last := X;
  TCnt<T>.Name := TCnt<T>.Name + '+';
end;

function TCnt<T>.Total: Integer;
begin
  Result := TCnt<T>.Count * 10 + Length(TCnt<T>.Name);
end;

class function TCnt<T>.Named: string;
begin
  Result := TCnt<T>.Name + IntToStr(TCnt<T>.Count);
end;

class procedure TCnt<T>.Reset;
begin
  TCnt<T>.Count := 0;
  TCnt<T>.Name := '';
end;

procedure Others;
var
  I: TDuo<Integer>;
  S, IS2: TDuo<string>;
  D: TDuo<Double>;
  B: TDuo<Byte>;
  L: TDuo<TLogged>;
begin
  I.A := 1;
  I.B := 2;
  S.A := 'x';
  S.B := 'y';
  D := I.Paired<Double>(2.5);
  Write('paired ', D.A:0:1, ' ', D.B:0:1, ' ');
  IS2 := I.Paired<string>('p');
  Write(IS2.A, IS2.B, ' ');
  IS2 := I.Twin<string>('q', 'r');
  Write(IS2.A, IS2.B, ' ');
  IS2 := S.Twin<string>('s', 't');
  Write(IS2.A, IS2.B, ' ');
  D := D.Paired<Double>(1.5);
  Write(D.A:0:1, ' ');
  I := I.Swapped;
  Write(I.A, I.B, ' ');
  WriteLn;
  B.A := 3;
  B.B := 4;
  Write('joined ', I.Joined<string>(S), ' ', S.Joined<Integer>(I), ' ', I.Joined<Byte>(B), ' ', B.Joined<Byte>(B), ' ');
  L.A.N := 1;
  L.B.N := 2;
  WriteLn;
  IS2 := L.Twin<string>('u', 'v');
  Write(IS2.A, IS2.B, ' ', L.Joined<string>(IS2), ' ');
  WriteLn;
end;

procedure Casts;
var
  I: TCast<Integer>;
  S: TCast<string>;
  L: TCast<TLogged>;
begin
  I.A := 3;
  Write('cast ');
  I.Show;
  I.Both;
  WriteLn;
  S.A := 'abc';
  S.Show;
  S.Both;
  WriteLn;
  L.A.N := 7;
  L.Show;
  WriteLn;
  L.Both;
  WriteLn;
end;

procedure Nested;
var
  N: TNest<Integer>;
  M: TNest<string>;
  L: TNest<TLogged>;
  Q: TLogged;
begin
  N.K := Default(TNest<Integer>.TKind);
  N.S := [];
  M.K := Default(TNest<string>.TKind);
  M.S := [];
  N.SetKind(1);
  N.SetKind(2);
  Write('nested ', Ord(N.Kind), ' ', N.Count, ' ', SizeOf(N), ' ');
  M.SetKind(0);
  Write(Ord(M.Kind), ' ', M.Count, ' ', SizeOf(M), ' ');
  N.Put(5, N.Kind);
  M.Put('x', M.Kind);
  Write(N.A, M.A, ' ');
  WriteLn;
  Q.N := 4;
  L.S := [];
  L.SetKind(2);
  L.Put(Q, L.Kind);
  Write(L.A.N, ' ', L.Count, ' ');
  WriteLn;
end;

procedure Inners;
var
  O: TOuterBox<Integer>;
  S, S2: TOuterBox<string>;
  L: TOuterBox<TLogged>;
  Q: TLogged;
begin
  WriteLn('inner');
  O.Tag := 0;
  O.Put(6);
  Write(O.Get, ' ', O.Tagged, ' ');
  S.Tag := 0;
  S.Put('s');
  S2 := S;
  S2.Put('t');
  Write(S.Get, S2.Get, ' ', S2.Tagged, ' ', SizeOf(S), ' ');
  WriteLn;
  Q.N := 5;
  L.Tag := 0;
  L.Put(Q);
  WriteLn;
  Write(L.Get.N, ' ', L.Tagged, ' ');
  WriteLn;
end;

procedure Counters;
var
  C: TCnt<Integer>;
  S: TCnt<string>;
begin
  C.Keep(1);
  C.Keep(2);
  S.Keep('a');
  Write('counters ', C.Total, ' ', S.Total, ' ', TCnt<Integer>.Last, ' ', TCnt<string>.Last, ' ');
  Write(TCnt<Integer>.Named, ' ', TCnt<string>.Named, ' ');
  TCnt<Integer>.Reset;
  Write(C.Total, ' ', S.Total, ' ');
  WriteLn;
end;

begin
  try
    Others;
    Casts;
    Nested;
    Inners;
    Counters;
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
I I paired 2.5 2.5 pp qr st 1.5 21 
joined 84 48 14 11 
uv 84 
F2 F1 I cast put4 | keep4 | take4 | 
put8 | keep8 | take8 | 
I A107 put4 F107 | 
I A107 keep4 F107 | I A107 take4 F107 | 
F7 I I nested 2 12 8 0 11 16 c a 5x 
A104 c 104 11 
F4 F104 wi4 wi8 wi8 I I wi4 I inner
6 108 st 216 24 
A105 A105 
I A205 205 108 F205 
F5 wf4 F105 F105 wf8 wf8 wf4 counters 22 11 2 a ++2 +1 0 11 
*)
