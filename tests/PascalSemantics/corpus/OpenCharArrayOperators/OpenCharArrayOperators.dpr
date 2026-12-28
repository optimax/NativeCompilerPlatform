program OpenCharArrayOperators;
{ An open array of characters as an operand, which dcc64 37.0 takes as a pointer to its first character (TO-DO-PAS
  "Native Pascal: A + 1 of an Open Array of Char as a Pointer, as dcc64"): plus or minus an integer of 4 bytes or fewer
  is a PChar or a PAnsiChar (a PWideChar's array of AnsiChar E2010), minus a pointer or nil or a pointer or nil minus it
  their distance, compared with a pointer or nil by its address, assigned to a PChar of its character (an untyped
  Pointer E2010); beside an Int64, a real, a Boolean, an enumeration, another open array or a static one, + E2008 and -
  E2015, + beside a pointer or nil E2015, compared with an integer or a static array E2015 and with a real or an
  enumeration E2008, and another operator E2015. An open array of other elements beside a number, a pointer or nil, as a
  static array: + and the comparisons E2008, - and * E2015. In a routine and a method, a const, var, out and value
  parameter. On dcc64's lines and messages; an open array of characters beside a string or a character, and two open
  arrays of characters compared, are left out (the Language Reference's section 16, item 6). }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);
  TObj = class
    procedure M(const A: array of Char);
  end;

var
  PC: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
  P: Pointer;
  PI: PInteger;
  N: NativeInt;
  I: Integer;
  I64: Int64;
  B: Byte;
  Bo: Boolean;
  E: TE;
  Z: array[0..3] of Char;
  ZA: array[0..3] of AnsiChar;
  O1: array[1..3] of Char;

procedure Chars(const A, A2: array of Char);
begin
  PC := A + 1;
  PC := 1 + A;
  PC := A - 1;
  PC := A + I;
  PC := A + B;
  PC := A + I64;
  N := A - PC;
  N := PC - A;
  N := A - P;
  N := A - nil;
  N := nil - A;
  N := PI - A;
  N := A - PI;
  N := A - A;
  N := A - A2;
  PA := A + 1;
  P := A + 1;
  PW := A + 1;
  PC := A;
  P := A;
  Bo := A = PC;
  Bo := A < PC;
  Bo := A > P;
  Bo := A = nil;
  Bo := A <> nil;
  Bo := nil = A;
  Bo := PI = A;
  PC := A * 2;
  PC := A + 1.5;
  PC := A + nil;
  PC := A + PC;
  PC := A + A2;
  Bo := A = 1;
  Bo := A = 1.5;
  N := A div 2;
  N := A mod 2;
  N := A shl 1;
  Bo := A = Z;
  Bo := Z = A;
  N := A - Z;
  N := Z - A;
  PC := A + Z;
  Bo := A = ZA;
  Bo := A = O1;
  N := A - O1;
  PC := A + True;
  PC := A + E;
  Bo := A = E;
end;

procedure Ansi(var A: array of AnsiChar);
begin
  PA := A + 1;
  PA := 2 + A;
  PA := A - 1;
  N := A - PA;
  N := PA - A;
  N := A - PC;
  PC := A + 1;
  P := A + 1;
  PA := A;
  PC := A;
  Bo := A = PC;
  Bo := A = PA;
end;

procedure Wide(A: array of WideChar);
begin
  PW := A + 1;
  PC := A + 1;
  N := A - PW;
end;

procedure Written(out A: array of Char);
begin
  PC := A + 1;
end;

procedure Others(const A: array of Byte; const AI: array of Integer);
begin
  P := A + 1;
  P := AI + 1;
  N := A - 1;
  N := A * 2;
  Bo := A = 1;
  Bo := A = nil;
  Bo := A = P;
  N := AI - P;
  Bo := AI = AI;
end;

procedure TObj.M(const A: array of Char);
begin
  PC := A + 2;
  N := A - PC;
  Bo := A <= PC;
  PC := A * 2;
end;

begin
end.
