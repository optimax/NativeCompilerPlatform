program CallErrors;
{ Wrong calls and expressions (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): no overload for the
  arguments (E2250), two equally good (E2251, also beside a third that costs more, dcc64 37.0's too), too many and too few arguments
  (E2034, E2035), an argument of another type (E2010), a var argument of another type (E2033) or no variable (E2197), a
  constant beyond its parameter's type (W1012, dcc64 37.0's warning, the call made with it cut to the type), an invalid typecast (E2089), operators on operands they do not take
  (E2015, an object beside an integer, as dcc64 37.0 reports it), a System routine's argument of a wrong type (E2008, E2054), and an error in an argument reported once.
  Written for these checks. }

type
  TShape = class
  end;

procedure Show(I: Integer); overload;
begin
end;

procedure Show(const S: string); overload;
begin
end;

procedure Both(A: Integer; B: Double); overload;
begin
end;

procedure Both(A: Double; B: Integer); overload;
begin
end;

procedure Pick(A: Integer; B: Double); overload;
begin
end;

procedure Pick(A: Double; B: Integer); overload;
begin
end;

procedure Pick(A: Double; B: Double); overload;
begin
end;

procedure Pair(A, B: Integer);
begin
end;

procedure Change(var Value: Integer);
begin
end;

procedure Small(B: Byte);
begin
end;

var
  I: Integer;
  D: Double;
  W: Word;
  Shape: TShape;
  Flag: Boolean;

begin
  Show(Shape);
  Both(1, 2);
  Pair(1, 2, 3);
  Pair(1);
  Pair('a', 2);
  Change(W);
  Change(5);
  Small(300);
  I := Integer(D);
  Flag := Shape * 2;
  Flag := I + Shape;
  I := Ord(D);
  WriteLn(Shape);
  Show(Missing);
  Pick(I, I);
end.
