program ErrorOnNextTokenLine;
{ An expression's error on the line of the token after it, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: An
  Expression's Error on the Line of the Token After It"): where its reading of the source has got to when it finds the
  error, the token after the value, the operand, the condition or the bound (E2010, W1012, E2015, E2008, E2012, E2001,
  E2021, E2018, E1012, W1022, W1023, W1024), after the ^ (E2017), the typecast (E2089), the indexed value (E2016, E2149),
  the target (E2064, E2129) or the expression statement's expression (E2014, E2076, E2035); a name no scope declares
  (E2003) at the name. npas reports each at its place where that is on dcc64's line, and at dcc64's token where that is
  on a later line. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record
    F: Integer;
  end;
  TFoo = class
  private
    FX: Integer;
  public
    procedure M0;
    property RO: Integer read FX;
  end;
  TSmall = 1..10;
  TArr = array[TSmall] of Integer;
  TEn = (eA, eB, eC);

var
  B: Boolean;
  L: Integer;
  S: string;
  O: TObject;
  Foo: TFoo;
  Ch: Char;
  Cd: Cardinal;
  Y: Byte;
  R: Double;
  D: array of Integer;
  A: TArr;
  E: TEn;
  Rec: TRec;

procedure TFoo.M0; begin end;
function Pair(X, Z: Integer): Integer; begin Result := X; end;

procedure Assignments;
begin
  if L > 0 then
    B := True and 'x'
  else
    L := 1;
  if L > 0 then
  begin
    L := S
  end;
  L := S

  ;
  L := 1 +
    S
    ;
  Ch := 1
    ;
  Y := 300
    ;
  L := Missing1
    ;
end;

procedure Operators;
begin
  B := not
    'x'
    ;
  B := O and
    B
    ;
  L := -S
    ;
  B := L = S
    ;
  B := Cd > L
    ;
  L := Cd + L
    ;
  B := 300 > Y
    ;
end;

procedure Conditions;
var
  I: Integer;
begin
  if 'a'
    then L := 1;
  while S
    do L := 1;
  repeat
    L := 1;
  until S
  ;
  for I := 'a'
    to 10 do L := 1;
  for I := 1 to 'z'
    do L := 1;
  case R
    of
    1: L := 1;
  end;
  case L of
    'a'
      : ;
  end;
  with L
    do ;
  raise 5
    ;
end;

procedure Values;
begin
  L := D['a'
    ];
  L := A[11
    ];
  L := L
    ^;
  L := Foo
    [1];
  L := Integer(S
    );
  L := Integer(S)
    ;
  L := Pair(1)
    ;
end;

procedure Statements;
begin
  L
    ;
  TFoo.M0
    ;
  Pair
    ;
  Foo.RO
    := 1;
  Pair(1, 2)
    := 1;
end;

begin
end.
