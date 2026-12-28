program InlineValueDotCut;
{ A dot after a name no scope declares in an inline variable's or constant's value among statements, as dcc64 37.0 reads
  it, as after an assignment's value: the name's E2003, the declaration ended at the dot, E2066 "Missing operator or
  semicolon" at the name after it, and a statement read from that name on (I + 1, an assignment I := 'b' with its E2010, a
  call with its argument's E2010, a second such dot's E2066); a declaration of two variables E2196 first; no E2066 where
  no name follows the dot or within 10 columns of the E2003; a dot in a call's argument "')' expected". Written for these
  checks (TO-DO-PAS "Native Pascal: A Dot After an Undeclared Name in an Inline Variable's or Constant's Value, as dcc64",
  its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Pair(A: Integer; B: Integer);
begin
end;

procedure A1;
begin
  var V1 := Lost1.                         X1;
end;

procedure A2;
begin
  var V2: Integer := Lost2.                I + 1;
  V2 := 'a';
end;

procedure A3;
begin
  const C3 = Lost3.                        I :=                 'b';
  WriteLn(C3);
end;

procedure A4;
begin
  var V4: Integer := Lost4.                Pair(1, 'x');
  V4 := 'a';
end;

procedure A5;
begin
  var V5: Integer := (Lost5).              I;
  V5 := 'a';
end;

procedure A6;
begin
  var V6: Integer := Lost6.                Gone6.               I;
  V6 := 'a';
end;

procedure A7;
begin
  const C7: Integer = Lost7.               I;
  WriteLn(C7);
end;

procedure A8;
begin
  var V8: Integer := -Lost8.               I;
  V8 := 'a';
end;

procedure A9;
begin
  var V9, W9: Integer := Lost9.            I;
  V9 := 'a';
end;

procedure A10;
begin
  var V10: Integer := Lost10.X10;
  V10 := 'a';
end;

procedure A11;
begin
  var V11: Integer := Lost11.
    WriteLn(1, 'x');
  V11 := 'a';
end;

procedure A12;
begin
  var V12: Integer := Lost12.              I
  V12 := 'a';
end;

procedure A13;
begin
  var V13: Integer := Lost13.;
  V13 := 'a';
end;

procedure A14;
begin
  var V14 := Abs(Lost14.                   X14);
end;

procedure A15;
begin
  var V15: Integer := Lost15(1).           I;
  V15 := 'a';
end;

begin
  var V16: Integer := Lost16.              I;
  V16 := 'a';
end.
