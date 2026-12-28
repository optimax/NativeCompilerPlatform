program AssignedAndSetString;
{ Assigned on class references (class of T) and nil; SetString from zero-based static and open character arrays
  (Char and AnsiChar), cross-width conversions, and nil buffers. }
uses
  System.SysUtils;

type
  TThing = class end;
  TThingClass = class of TThing;
  TA1252 = type AnsiString(1252);

procedure TestAssigned;
var
  C: TThingClass;
begin
  C := nil;
  WriteLn('ClassRef nil: ', Assigned(C));
  C := TThing;
  WriteLn('ClassRef set: ', Assigned(C));
  WriteLn('Assigned(nil): ', Assigned(nil));
end;

procedure TestOpen(const C: array of Char; const A: array of AnsiChar);
var
  S: string;
  AStr: AnsiString;
  U: UTF8String;
begin
  SetString(S, C, 3);
  WriteLn('Open C->S: ', S);
  SetString(AStr, A, 3);
  WriteLn('Open A->A: ', AStr);
  SetString(S, A, 3);
  WriteLn('Open A->S: ', S);
  SetString(U, C, 3);
  WriteLn('Open C->U: ', U, ' cp=', StringCodePage(U));
end;

procedure TestSetString;
var
  S: string;
  W: WideString;
  A: AnsiString;
  U: UTF8String;
  R: RawByteString;
  A52: TA1252;
  Buf0: array[0..9] of Char;
  ABuf0: array[0..9] of AnsiChar;
  P: PChar;
  PA: PAnsiChar;
begin
  Buf0 := 'Hello'#0'XYZ';
  SetString(S, Buf0, 5);
  WriteLn('S Buf0 5: ', S, ' len=', Length(S));
  SetString(S, Buf0, 8);
  WriteLn('S Buf0 8 len=', Length(S), ' [6]=', Ord(S[6]), ' [7]=', S[7]);
  SetString(S, PChar(nil), 3);
  WriteLn('S nil 3 len=', Length(S));
  SetString(S, PChar(nil), -2);
  WriteLn('S nil -2 len=', Length(S));
  SetString(S, nil, 0);
  WriteLn('S nil 0 len=', Length(S));

  SetString(W, Buf0, 5);
  WriteLn('W Buf0 5: ', W);

  ABuf0 := 'world'#0'123';
  SetString(A, ABuf0, 5);
  WriteLn('A ABuf0 5: ', A, ' len=', Length(A));
  SetString(U, ABuf0, 5);
  WriteLn('U ABuf0 5: ', U, ' cp=', StringCodePage(U));
  SetString(R, ABuf0, 5);
  WriteLn('R ABuf0 5: ', R);
  SetString(A52, ABuf0, 5);
  WriteLn('A52 ABuf0 5: ', A52, ' cp=', StringCodePage(A52));

  SetString(A, PAnsiChar(nil), 4);
  WriteLn('A nil 4 len=', Length(A));
  SetString(A, PAnsiChar(nil), -1);
  WriteLn('A nil -1 len=', Length(A));

  // Cross-width SetString: AnsiChar array/pointer into Unicode string, Char array/pointer into byte string
  SetString(S, ABuf0, 5);
  WriteLn('S ABuf0 5: ', S);
  SetString(A, Buf0, 5);
  WriteLn('A Buf0 5: ', A);

  Buf0 := 'caf'#$00E9'!';
  P := @Buf0[0];
  SetString(U, P, 4);
  WriteLn('U PChar len=', Length(U), ' cp=', StringCodePage(U), ' b4=', Ord(U[4]), ' b5=', Ord(U[5]));
  PA := 'hi!';
  SetString(S, PA, 2);
  WriteLn('S PAnsiChar: ', S);

  TestOpen(['X', 'Y', 'Z', 'W'], ['a', 'b', 'c', 'd']);
end;

begin
  TestAssigned;
  TestSetString;
end.

(* Output:
ClassRef nil: FALSE
ClassRef set: TRUE
Assigned(nil): FALSE
S Buf0 5: Hello len=5
S Buf0 8 len=8 [6]=0 [7]=X
S nil 3 len=3
S nil -2 len=0
S nil 0 len=0
W Buf0 5: Hello
A ABuf0 5: world len=5
U ABuf0 5: world cp=65001
R ABuf0 5: world
A52 ABuf0 5: world cp=1252
A nil 4 len=4
A nil -1 len=0
S ABuf0 5: world
A Buf0 5: Hello
U PChar len=5 cp=65001 b4=195 b5=169
S PAnsiChar: hi
Open C->S: XYZ
Open A->A: abc
Open A->S: abc
Open C->U: XYZ cp=65001
*)
