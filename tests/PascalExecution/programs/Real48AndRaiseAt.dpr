program Real48AndRaiseAt;
{ Real48 and raise … at (TO-DO-PAS "Native Pascal: Real48 and raise … at"): a Real48 stored in its 6 bytes, Delphi's
  layout (1.0 is $81 and five zeroes), in a variable, a record's field, an array's element, a dynamic array, a typed
  constant, a file of Real48, a parameter and a function's result; converted to and from a Double where it is read and
  written, rounded to its 39 bits, 0 below its range and EOverflow beyond it; its arithmetic and comparisons a Double's;
  Str, Val, Read, Write and a variant of one. raise E at A, which ExceptAddr gives the handler, nil outside one, and an
  address where an exception raised without one or an operation's failure was raised, as dcc64 37.0 gives (TO-DO-PAS
  "Native Pascal: ExceptAddr as the Raise's Address"); raise; carrying it on; ExceptionErrorMessage's text. }
uses
  System.SysUtils, System.Variants;

type
  TRec = record
    B: Byte;
    R: Real48;
    W: Word;
  end;

const
  Half: Real48 = 0.5;

function Twice(X: Real48): Real48;
begin
  Result := X * 2;
end;

procedure Bump(var X: Real48);
begin
  X := X + 1;
end;

procedure Real48s;
var
  R, S, Back: Real48;
  D: Double;
  A: array[1..3] of Real48;
  Values: array of Real48;
  Rec: TRec;
  P: PByte;
  I, Code: Integer;
  Text: string;
  V: Variant;
  F: file of Real48;
  T: TextFile;
begin
  WriteLn('-- Real48');
  WriteLn('sizes ', SizeOf(Real48), ' ', SizeOf(TRec), ' offset ', NativeUInt(@Rec.R) - NativeUInt(@Rec));
  R := 1;
  P := PByte(@R);
  for I := 0 to 5 do
    Write(IntToHex(P[I], 2), ' ');
  WriteLn;
  R := -2.5;
  for I := 0 to 5 do
    Write(IntToHex(P[I], 2), ' ');
  WriteLn;
  R := 1.5;
  D := R;
  S := R * 2 + 0.25;
  WriteLn(D:0:4, ' ', S:0:4, ' ', R < S, ' ', R = 1.5, ' ', S >= 4);
  R := 1 / 3;
  D := R;
  WriteLn('a third ', D:0:15, ' ', D = 1 / 3);
  R := -0.1;
  WriteLn(R:0:10);
  A[2] := 3.25;
  Rec.R := A[2] / 2;
  WriteLn('array and field ', Rec.R:0:4, ' ', A[2]:0:2);
  SetLength(Values, 2);
  Values[1] := 4.75;
  WriteLn('dynamic ', Values[1]:0:2, ' ', Values[0]:0:2);
  R := Twice(Half);
  Bump(R);
  WriteLn('parameters ', R:0:2);
  WriteLn('functions ', Trunc(Real48(7.9)), ' ', Round(S), ' ', Abs(-Half):0:3, ' ', Frac(S):0:2);
  R := 1E38;
  WriteLn('large ', R:0:0);
  try
    R := 1E39;
    WriteLn('no overflow');
  except
    on E: EOverflow do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  R := 1E-40;
  WriteLn('below its range ', R:0:4);
  R := 12.375;
  Str(R:0:3, Text);
  Val('6.5', S, Code);
  WriteLn('str and val ', Text, ' ', S:0:2, ' ', Code);
  V := R;
  S := V * 2;
  WriteLn('variant ', VarToStr(V), ' ', S:0:2);
  AssignFile(F, 'real48.bin');
  Rewrite(F);
  R := 2.5;
  Write(F, R);
  R := -7.125;
  Write(F, R);
  CloseFile(F);
  Reset(F);
  Write('file of Real48 ', FileSize(F), ' ');
  Read(F, Back);
  Write(Back:0:3, ' ');
  Read(F, Back);
  WriteLn(Back:0:3);
  CloseFile(F);
  Erase(F);
  AssignFile(T, 'real48.txt');
  Rewrite(T);
  WriteLn(T, '6.25');
  CloseFile(T);
  Reset(T);
  Read(T, R);
  CloseFile(T);
  Erase(T);
  WriteLn('read ', R:0:2, ' ', Format('%.2f', [Double(R)]));
end;

procedure Fail(Code: Integer);
begin
  raise EArgumentException.CreateFmt('bad code %d', [Code]) at Pointer($1234);
end;

procedure RaiseAt;
var
  Buffer: array[0..255] of Char;
  N, Zero: Integer;
  Text: string;
begin
  WriteLn('-- raise at');
  WriteLn('outside: ', ExceptAddr = nil);
  try
    Fail(7);
  except
    on E: Exception do
    begin
      WriteLn(E.Message, ' at ', IntToHex(NativeUInt(ExceptAddr), 4));
      N := ExceptionErrorMessage(E, ExceptAddr, @Buffer[0], Length(Buffer));
      Text := StringReplace(string(PChar(@Buffer[0])), ExtractFileName(ParamStr(0)), 'the program', []);
      WriteLn(N - Length(ExtractFileName(ParamStr(0))), ' ', Text);
      try
        raise Exception.Create('inner');
      except
        WriteLn('inner: ', ExceptAddr = nil);
      end;
      WriteLn('restored: ', IntToHex(NativeUInt(ExceptAddr), 4));
    end;
  end;
  WriteLn('after: ', ExceptAddr = nil);
  try
    try
      raise Exception.Create('again') at Pointer(42);
    except
      raise;
    end;
  except
    WriteLn('re-raised: ', NativeUInt(ExceptAddr));
  end;
  Zero := 0;
  try
    raise Exception.Create('first') at Pointer(99);
  except
  end;
  try
    WriteLn(10 div Zero);
  except
    on E: EDivByZero do
      WriteLn('division: ', ExceptAddr = nil);
  end;
  N := ExceptionErrorMessage(Exception.Create('short'), nil, @Buffer[0], 10);
  WriteLn('truncated ', N, ' [', string(PChar(@Buffer[0])), ']');
end;

begin
  Real48s;
  RaiseAt;
end.

(* Output:
-- Real48
sizes 6 10 offset 2
81 00 00 00 00 00 
82 00 00 00 00 A0 
1.5000 3.2500 TRUE TRUE FALSE
a third 0.333333333333485 FALSE
-0.1000000000
array and field 1.6250 3.25
dynamic 4.75 0.00
parameters 2.00
functions 7 3 0.500 0.25
large  1.0E+0038
EOverflow: Floating point overflow
below its range 0.0000
str and val 12.375 6.50 0
variant 12.375 24.75
file of Real48 2 2.500 -7.125
read 6.25 6.25
-- raise at
outside: TRUE
bad code 7 at 1234
73 Exception EArgumentException in module the program at 0000000000001234.
bad code 7.
inner: FALSE
restored: 1234
after: TRUE
re-raised: 42
division: FALSE
truncated 9 [Exception]
*)
