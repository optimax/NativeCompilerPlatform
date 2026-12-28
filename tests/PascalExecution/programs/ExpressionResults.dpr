program ExpressionResults;

{ The result of a call made in an expression, as dcc64 37.0 keeps it (TO-DO-PAS "Native Pascal: A Call's Counted Result in
  an Expression Kept Until the Routine's End"): an interface or a record holding one, used in an expression (a method
  called on it, a field read, an argument, a condition, a property's reader, an operand), is kept in a hidden local until
  the routine ends, a loop's next pass replacing it, and released then, after the results of calls made as statements and
  before the locals, the last made first (an argument's call after the call it is given to), a record's fields from the
  last; an exception or Exit leaving the routine releases them too, and a try block keeps them past its end. A local
  variable, a value parameter or Result assigned a call's result takes it as it is; a field, an element, a global and a
  var parameter take it through a hidden local, so that clearing them does not release it. The program's block keeps its
  own until it ends. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  INum = interface
    function N: Integer;
  end;

  TNum = class(TInterfacedObject, INum)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
  end;

  TPair = record
    A, B: INum;
  end;

  THolder = class
    function GetNum: INum;
    property Num: INum read GetNum;
  end;

  TBox = class
    F: INum;
    R: TPair;
  end;

constructor TNum.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
  WriteLn('create ', AN);
end;

destructor TNum.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TNum.N: Integer;
begin
  Result := FN;
end;

function THolder.GetNum: INum;
begin
  Result := TNum.Create(300);
end;

function MakeIntf(N: Integer): INum;
begin
  Result := TNum.Create(N);
end;

function MakePair(A, B: Integer): TPair;
begin
  Result.A := TNum.Create(A);
  Result.B := TNum.Create(B);
end;

procedure UseIntf(const I: INum);
begin
  WriteLn('use ', I.N);
end;

procedure UseValue(I: INum);
begin
  WriteLn('use value ', I.N);
end;

procedure UsePair(const P: TPair);
begin
  WriteLn('use pair ', P.A.N);
end;

var
  G: INum;
  GP: TPair;

procedure InExpressions;
var
  I: Integer;
  L: INum;
  P: TPair;
  H: THolder;
begin
  WriteLn('1 ', MakeIntf(1).N);
  WriteLn('2 ', MakePair(21, 22).A.N);
  UseIntf(MakeIntf(3));
  UseValue(MakeIntf(4));
  UsePair(MakePair(51, 52));
  if MakeIntf(6) <> nil then WriteLn('6 not nil');
  L := MakeIntf(7);
  L := nil;
  WriteLn('7 cleared');
  G := MakeIntf(8);
  G := nil;
  WriteLn('8 cleared');
  P := MakePair(91, 92);
  P.B := nil;
  P.A := nil;
  WriteLn('9 cleared');
  GP := MakePair(101, 102);
  GP.B := nil;
  GP.A := nil;
  WriteLn('10 cleared');
  for I := 1 to 2 do
    WriteLn('loop ', MakeIntf(110 + I).N);
  WriteLn('13 ', MakeIntf(131).N + MakeIntf(132).N);
  begin
    WriteLn('block ', MakeIntf(14).N);
  end;
  with MakeIntf(15) do
    WriteLn('with ', N);
  UseIntf(MakeIntf(MakeIntf(16).N + 1));
  H := THolder.Create;
  WriteLn('prop ', H.Num.N);
  H.Free;
  WriteLn('end of expressions');
end;

procedure ToVar(var V: INum);
begin
  V := MakeIntf(33);
  V := nil;
  WriteLn('33 cleared');
end;

function ToResult: INum;
begin
  Result := MakeIntf(34);
  Result := nil;
  WriteLn('34 cleared');
end;

procedure ToValue(V: INum);
begin
  V := MakeIntf(35);
  V := nil;
  WriteLn('35 cleared');
end;

procedure Targets;
var
  P: TPair;
  B: TBox;
  A: array[0..1] of INum;
  D: array of INum;
  L: INum;
begin
  P.A := MakeIntf(31);
  P.A := nil;
  WriteLn('31 cleared');
  B := TBox.Create;
  B.F := MakeIntf(32);
  B.F := nil;
  WriteLn('32 cleared');
  ToVar(L);
  ToResult;
  ToValue(nil);
  A[1] := MakeIntf(36);
  A[1] := nil;
  WriteLn('36 cleared');
  SetLength(D, 1);
  D[0] := MakeIntf(37);
  D[0] := nil;
  WriteLn('37 cleared');
  B.R := MakePair(381, 382);
  B.R.B := nil;
  B.R.A := nil;
  WriteLn('38 cleared');
  L := MakeIntf(MakeIntf(39).N);
  L := nil;
  WriteLn('39 cleared');
  B.Free;
  WriteLn('end of targets');
end;

procedure WithStatements;
var
  L: INum;
begin
  L := MakeIntf(400);
  MakeIntf(41);
  WriteLn('use ', MakeIntf(42).N);
  MakeIntf(43);
  WriteLn('use ', MakeIntf(44).N);
  WriteLn('end of statements');
end;

procedure Raises;
begin
  WriteLn('use ', MakeIntf(45).N);
  raise Exception.Create('boom');
end;

procedure Exits(Leave: Boolean);
begin
  WriteLn('use ', MakeIntf(46).N);
  if Leave then Exit;
  WriteLn('not reached');
end;

procedure InTry;
begin
  try
    WriteLn('use ', MakeIntf(47).N);
  finally
    WriteLn('finally');
  end;
  WriteLn('after try');
end;

function Twice: Integer;
begin
  Result := MakeIntf(48).N;
  Result := Result + MakeIntf(49).N;
  WriteLn('end of twice');
end;

begin
  InExpressions;
  Targets;
  WithStatements;
  try
    Raises;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  Exits(True);
  InTry;
  WriteLn('twice ', Twice);
  WriteLn('main ', MakeIntf(50).N);
  WriteLn('end of main');
end.

(* Output:
1 create 1
1
2 create 21
create 22
21
create 3
use 3
create 4
use value 4
create 51
create 52
use pair 51
create 6
6 not nil
create 7
destroy 7
7 cleared
create 8
8 cleared
create 91
create 92
destroy 92
destroy 91
9 cleared
create 101
create 102
10 cleared
loop create 111
111
loop create 112
destroy 111
112
13 create 131
create 132
263
block create 14
14
create 15
with 15
create 16
create 17
use 17
prop create 300
300
end of expressions
destroy 300
destroy 16
destroy 17
destroy 14
destroy 132
destroy 131
destroy 112
destroy 102
destroy 101
destroy 8
destroy 6
destroy 52
destroy 51
destroy 4
destroy 3
destroy 22
destroy 21
destroy 1
destroy 15
create 31
31 cleared
create 32
32 cleared
create 33
33 cleared
destroy 33
create 34
destroy 34
34 cleared
create 35
destroy 35
35 cleared
create 36
36 cleared
create 37
37 cleared
create 381
create 382
38 cleared
create 39
create 39
destroy 39
39 cleared
end of targets
destroy 39
destroy 382
destroy 381
destroy 37
destroy 36
destroy 32
destroy 31
create 400
create 41
use create 42
42
create 43
use create 44
44
end of statements
destroy 43
destroy 41
destroy 44
destroy 42
destroy 400
use create 45
45
destroy 45
caught boom
use create 46
46
destroy 46
use create 47
47
finally
after try
destroy 47
twice create 48
create 49
end of twice
destroy 49
destroy 48
97
main create 50
50
end of main
destroy 50
*)
