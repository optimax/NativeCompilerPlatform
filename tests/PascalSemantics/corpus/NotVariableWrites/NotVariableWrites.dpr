program NotVariableWrites;
{ Writing a part of what is not a variable (TO-DO-PAS "Native Pascal: Writing a Field of What Is Not a Variable"), E2064
  as dcc64 37.0 reports it: a field, a nested field, an array's element and a string's character of a function's result,
  of a const parameter (a const [Ref] one, a const static or open array, an untyped one's typecast), of a typed constant,
  of a property's value, of a method's result, of a typecast of these and of a value a class operator converts; a
  record's property that a field writes, a member named bare in a with statement over these, and Inc and Dec of them.
  Such a part as a var argument is refused too, E2197 (Constant object cannot be passed as var parameter) as dcc64
  reports it (TO-DO-PAS "Native Pascal: E2197 for a Constant Object Given as a var Argument"). What may be written stays so: a var, out or value parameter's parts, a
  local's, a pointer's target, an object's field, a dynamic array's element, a variable's typecast, a property that a
  setter writes, a method called on a function's result, and a function's name in its own body, its Result. Written for
  these checks. }

type
  TInner = record
    V: Integer;
    Items: array[0..3] of Integer;
  end;

  TRec = record
    X: Integer;
    Inner: TInner;
    Items: array[0..3] of Integer;
    function GetX: Integer;
    procedure SetX(Value: Integer);
    procedure Bump;
    property FieldX: Integer read X write X;
    property SetterX: Integer read GetX write SetX;
  end;

  TWords = record
    W: array[0..9] of Integer;
  end;

  TText = record
    Name: string;
    Values: array of Integer;
  end;

  PRec = ^TRec;

  TKeeper = class
    Field: Integer;
    Rec: TRec;
    function GetRec: TRec;
    property FieldRec: TRec read Rec write Rec;
    property GetterRec: TRec read GetRec write Rec;
  end;

  TRecs = array[0..3] of TRec;
  TNumbers = array[0..3] of Integer;

  TConverted = record
    X: Integer;
    class operator Implicit(const A: Integer): TConverted;
  end;

  TSource = record
    X: Integer;
    class operator Explicit(const S: TSource): TConverted;
  end;

function TRec.GetX: Integer;
begin
  Result := X;
end;

procedure TRec.SetX(Value: Integer);
begin
  X := Value;
end;

procedure TRec.Bump;
begin
  Inc(X);
end;

function TKeeper.GetRec: TRec;
begin
  Result := Rec;
end;

class operator TConverted.Implicit(const A: Integer): TConverted;
begin
  Result.X := A;
end;

class operator TSource.Explicit(const S: TSource): TConverted;
begin
  Result.X := S.X;
end;

function MakeRec: TRec;
begin
  Result.X := 0;
end;

function MakeRecs: TRecs;
begin
  Result[0].X := 0;
end;

function MakeText: TText;
begin
  Result.Name := 'abc';
end;

function MakeName: string;
begin
  Result := 'abc';
end;

function MakePtr: PRec;
begin
  Result := nil;
end;

function MakeKeeper: TKeeper;
begin
  Result := nil;
end;

procedure Change(var I: Integer);
begin
  I := 1;
end;

const
  Fixed: TRec = (X: 1);

{ A function's result. }
procedure Results(I: Integer);
var
  L: TRec;
begin
  MakeRec.X := 1;
  MakeRec.Inner.V := 1;
  MakeRec.Items[0] := 1;
  MakeRec.Inner.Items[1] := 1;
  MakeRecs[0].X := 1;
  MakeRecs[0] := L;
  MakeRec().X := 1;
  MakeName[1] := 'a';
  MakeText.Name[1] := 'a';
  MakeRec.FieldX := 1;
  with MakeRec do X := 1;
  with MakeRec do Inner.V := 1;
  with MakeRec do FieldX := 1;
  Inc(MakeRec.X);
  Dec(MakeRec.Inner.V);
  Change(MakeRec.X);
  TConverted(I).X := 1;
  TConverted(5).X := 1;
  MakeRec.SetterX := 1;
  MakeRec.Bump;
  with MakeRec do Bump;
  MakePtr^.X := 1;
  MakeKeeper.Field := 1;
  MakeKeeper.Rec.Inner.V := 1;
  MakeText.Values[0] := 1;
  with MakeKeeper do Field := 1;
  with MakePtr^ do X := 1;
end;

{ A const parameter. }
procedure Consts(const R: TRec; const Recs: TRecs; const K: TKeeper; const Untyped; const S: string; const D: TText;
  const [Ref] RR: TRec; const P: PRec; const I: Integer; const Numbers: TNumbers; const Open: array of Integer);
var
  L: TRec;
begin
  R.X := 1;
  R.Inner.V := 1;
  R.Items[0] := 1;
  Recs[0].X := 1;
  Recs[0] := L;
  Recs[0].Inner.Items[0] := 1;
  Numbers[0] := 1;
  Open[0] := 1;
  S[1] := 'a';
  D.Name[1] := 'a';
  RR.X := 1;
  R.Inner := L.Inner;
  R.FieldX := 1;
  with R do X := 1;
  with R do Inner.Items[0] := 1;
  with R do FieldX := 1;
  Inc(R.X);
  Inc(Recs[0].X);
  Change(R.X);
  Change(Recs[0].X);
  TWords(R).W[0] := 1;
  TRec(R).X := 1;
  TRec(R) := L;
  TRec(Untyped).X := 1;
  Integer(Untyped) := 1;
  TConverted(I).X := 1;
  K.Field := 1;
  K.Rec.X := 1;
  TKeeper(K).Field := 1;
  D.Values[0] := 1;
  P^.X := 1;
  PRec(@R)^.X := 1;
  R.SetterX := 1;
  R.Bump;
  with R do Bump;
  with K do Field := 1;
  Change(K.Field);
end;

{ A typed constant, a property's value, a method's result, a value a class operator converts. }
procedure Others(K: TKeeper; const Src: TSource);
var
  L: TRec;
begin
  Fixed.X := 1;
  K.FieldRec.X := 1;
  K.GetterRec.X := 1;
  K.GetRec.X := 1;
  TConverted(Src).X := 1;
  L.X := 1;
  K.FieldRec := L;
  K.Rec.X := 1;
end;

{ What may be written. }
procedure Variables(var R: TRec; out O: TRec; V: TRec; P: Pointer; var Recs: TRecs; var Untyped; Open: array of Integer;
  S: string);
var
  L: TRec;
  Locals: TRecs;
begin
  R.X := 1;
  O.X := 1;
  V.Inner.Items[0] := 1;
  L.Items[1] := 1;
  Locals[1].Inner.Items[2] := 1;
  Recs[0].X := 1;
  PRec(P)^.X := 1;
  TWords(L).W[0] := 1;
  TWords(R).W[0] := 1;
  TRec(Untyped).X := 1;
  TRec(V).X := 1;
  Integer(Untyped) := 1;
  R.FieldX := 1;
  with L do X := 1;
  with R do Inner.V := 1;
  Inc(V.X);
  Change(L.X);
  Open[0] := 1;
  S[1] := 'a';
end;

{ A function's name in its own body: its Result where it begins an assignment's target, else its call. }
function OwnResult: TRec;

  procedure Nested;
  begin
    OwnResult.Items[1] := 4;
  end;

begin
  OwnResult.X := 1;
  OwnResult.Inner.V := 2;
  OwnResult.Items[0] := 3;
  OwnResult.FieldX := 5;
  Nested;
  with OwnResult do Items[0] := 3;
  (OwnResult).X := 1;
  Inc(OwnResult.X);
  Change(OwnResult.X);
end;

function OwnNumbers: TNumbers;
begin
  OwnNumbers[1] := 1;
end;

begin
end.
