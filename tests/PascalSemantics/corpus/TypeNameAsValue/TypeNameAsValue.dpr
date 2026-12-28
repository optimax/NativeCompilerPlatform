program TypeNameAsValue;

{$APPTYPE CONSOLE}

// A type's name that is no class's as a value, as dcc64 37.0 reads it, a typecast whose parenthesis is missing: "'('
// expected" at the token after the name, which it skips, the statement ending there, checked at the next token (E2010
// where the type does not go to the variable, else E2066 there), the errors close together left out; as an operator's
// left operand the operator skipped, the statement ending at the name; a while's header skipped up to end.

type
  TRec = record
    F: Integer;
  end;
  TEnum = (A1, A2);
  TPtr = ^Integer;
  TC = class
    procedure M;
  end;

var
  B: Boolean;
  I: Integer;
  P: Pointer;
  R: TRec;
  E: TEnum;

procedure P1;
begin
  B := TRec;
  I := 'a';
  I := 'b';
end;

procedure P2;
begin
  I := TEnum;
  I := 'c';
  I := 'd';
end;

procedure P3;
begin
  P := TPtr;
  I := 'e';
  I := 'f';
end;

procedure P4;
begin
  I := Integer;
  I := 'g';
  I := 'h';
end;

procedure P5;
begin
  B := TRec;  I := 'i';
  I := 'j';
end;

procedure P6;
begin
  E := TEnum;
  I := 'k';
  I := 'l';
end;

procedure P7;
begin
  B := TRec = R;
  I := 'm';
  I := 'n';
end;

procedure P8;
begin
  while TRec = R do
    I := 'o';
  I := 'p';
  I := 'q';
end;

procedure P9;
begin
  B := R = TRec;
  I := 'r';
  I := 's';
end;

procedure P10;
begin
  I := TEnum + 1;
  I := 't';
  I := 'u';
end;

procedure P11;
begin
  I := Integer                 ;
  I := 'v';
  I := 'w';
end;

procedure P12;
begin
  I := 'x';
  B := TRec
end;

procedure TC.M;
begin
  I := Integer;  I := 'y';
  I := 'z';
end;

begin
  B := TRec;
  I := 'a';
  I := 'b';
end.
