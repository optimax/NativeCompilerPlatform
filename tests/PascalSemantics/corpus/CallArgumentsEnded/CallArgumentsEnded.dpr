program CallArgumentsEnded;

{$APPTYPE CONSOLE}

// A call whose arguments end at a semicolon, its parenthesis missing, as dcc64 37.0 reads it: the call checked there with
// every parameter wanted (E2035 for Two(1; and for D(1; of a parameter with a default, E2034, E2250 by the overloads of
// that many parameters), else "')' expected" there, for WriteLn "',' or ')' expected"; Gone(1; E2003 alone.

type
  TC = class
    procedure M(A: Integer);
  end;
  TProc = procedure(A: Integer);

procedure TC.M(A: Integer); begin end;
procedure Take1(B: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;
procedure D(A: Integer; B: Integer = 0); begin end;
procedure Ov(A: Integer); overload; begin end;
procedure Ov(A, B: Integer); overload; begin end;
procedure Ov3(A: Integer); overload; begin end;
procedure Ov3(A, B, C: Integer); overload; begin end;
procedure None; begin end;

var
  J: Integer;
  O: TC;
  Pr: TProc;

begin
  J := Two(1;
  J := 'a';
  D(1;
  J := 'b';
  Ov(1;
  J := 'c';
  O.M(1;
  J := 'd';
  Pr(1;
  J := 'e';
  J := Integer(1;
  J := 'f';
  WriteLn(1, 2;
  J := 'g';
  D(1, 2;
  J := 'h';
  Take1(1 + 2;
  J := 'i';
  J := Ord(1;
  J := 'j';
  None(1;
  J := 'k';
  J := Two(1, 2, 3;
  J := 'l';
  Gone(1;
  J := 'm';
  Inc(J;
  J := 'n';
  Ov3(1, 2;
  J := 'o';
end.
