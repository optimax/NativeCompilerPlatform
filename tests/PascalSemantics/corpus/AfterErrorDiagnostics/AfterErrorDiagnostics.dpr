program AfterErrorDiagnostics;
{ Diagnostics after an error as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: Diagnostics After an Error as dcc64 Gives
  Them"). A name no scope declares is E2003 once, then known in its routine or in the unit: a value of it is in error,
  nothing more reported; a type of it E2007, E2005 in a routine's heading. An operand in error leaves is and as E2015,
  and, or and xor E2015 beside a Boolean; beside an integer or another operand in error, and under -, it is an Integer
  (E2010 'string' and 'Integer'); a comparison of it is a Boolean; a value in error cast is of the type. A call's arguments
  are checked one after another, past one in error, each wrong one reported, an argument's own errors before the next
  argument's. An error at most 10 columns after the last one on its line is left out: Pair('a', 'b') is one E2010,
  Pair(Missing) E2003 alone, Three(1, 'b') no E2035, X := 'a'; Y := 'b' one E2010. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{11111111-2222-3333-4444-555555555555}']
  end;
  TFoo = class
    procedure M(A, B: Integer);
  end;
  TBar = class
    F: TMissingA;
    G: TMissingA;
  end;
  TProc = procedure(A, B: Integer);

const
  K1 = GlobalMissing;
  K2 = GlobalMissing;

var
  V1: TMissingB;
  V2: TMissingB;

procedure TFoo.M(A, B: Integer); begin end;

procedure Pair(A, B: Integer); begin end;
procedure Three(A, B, C: Integer); begin end;
procedure Bytes(A, B: Byte); begin end;
procedure Ov(A: Integer); overload; begin end;
procedure Ov(A: string); overload; begin end;
procedure ByVar(var A: Integer; B: Integer); begin end;
procedure Heading1(A: TMissingC); begin end;
procedure Heading2(A: TMissingC); begin end;
procedure Heading3(A: TMissingB); begin end;

procedure Once;
var
  X: Integer;
  S: string;
  B: Boolean;
begin
  X := Missing;
  X := Missing + 1;
  S := Missing;
  B := Missing;
  Missing := 2;
  Missing(1);
  if Missing then
    Writeln;
  X := TMissingB(1);
  X := GlobalMissing;
  for LoopMissing := 1 to 2 do
    X := LoopMissing;
end;

procedure Again;
var
  X: Integer;
begin
  X := Missing;
end;

procedure Outer;
const
  C = Lost;
  procedure Inner;
  var
    X: Integer;
  begin
    X := Lost;
  end;
var
  L1: TMissingD;
  L2: TMissingD;
begin
  Inner;
end;

procedure Operators;
var
  X: Integer;
  B: Boolean;
  S: string;
  O: TObject;
  I: IInterface;
begin
  B := Lost1 is IFoo;
  I := Lost2 as IFoo;
  B := Lost3 is TObject;
  O := Lost4 as TObject;
  B := O is UndeclaredClass;
  B := Lost6 and True;
  B := Lost7 or (X > 0);
  B := Lost8 xor (X = 1);
  B := Lost9 = True;
  S := Lost10 and 255;
  S := Lost11 + 1000;
  S := LostLeft12 - LostRight13;
  S := Lost14 div 20;
  S := -UndeclaredValue15;
  S := Lost16 < 1000;
  S := TObject(UndeclaredObject17);
  X := Lost18 + 'a';
  S := not Lost19;
end;

procedure Calls;
var
  O: TFoo;
  P: TProc;
begin
  Pair('a',          Missing1);
  Pair(Missing2,          'a');
  Three(Missing3,          'a',          'b');
  Three('a',            1);
  Bytes(300,            Missing4);
  Ov(Missing5,             1);
  O.M('a',            Missing6);
  P('a',            Missing7);
  ByVar(1,            Missing8);
  Pair('a', 'b');
  Pair(Missing9);
  Three(1, 'b');
  Pair('a', Missing10);
end;

procedure Floods;
var
  X, Y: Integer;
begin
  X := Missing + Gone;
  X := 'a'; Y := 'b';
  X := 'a'; X := Gone2;
  X := 'a';      Y := 'b';
end;

begin
end.
