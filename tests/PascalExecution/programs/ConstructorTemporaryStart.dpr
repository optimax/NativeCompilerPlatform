program ConstructorTemporaryStart;
{ A record constructor called on a custom managed record's type, or on a record's holding one, and Default(T), make a
  temporary of the statement's that is initialized when the statement starts, before anything else it does, whether its
  evaluation reaches the call or not, and finalized when it ends, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: A Record
  Constructor's Temporary Initialized When Its Statement Starts, as dcc64"): several of one statement in the order its
  calls are evaluated, the inner first, finalized from the last; an if statement's condition's finalized before its
  branch runs, a function's result's too; a while or repeat loop's condition's each time it is evaluated; a nested
  statement's when it starts; where the statement raises before the call, or another temporary's Initialize raises,
  those begun are finalized. An inline variable given a record constructor's call on its type is the record the
  constructor works on, in no temporary and with no Assign, as dcc64 makes it; an assignment's target takes the
  temporary with Assign. Init and Fin are the operators, with the record's serial number. Written for these checks;
  dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TBox = record
    N: Integer;
    class operator Initialize(out D: TBox);
    class operator Finalize(var D: TBox);
    class operator Assign(var D: TBox; const [ref] S: TBox);
    constructor Create(AN: Integer);
  end;

  TOuter = record
    K: Integer;
    B: TBox;
    constructor Create(AK: Integer);
  end;

  TQ = record
    Z: Integer;
    class operator Initialize(out D: TQ);
    class operator Finalize(var D: TQ);
    constructor Create(AZ: Integer);
  end;

  THolder = class
  private
    FV: Integer;
    procedure SetV(AV: Integer);
  public
    property V: Integer read FV write SetV;
  end;

var
  Serial: Integer;
  RaiseQ: Boolean;
  G: TBox;

class operator TBox.Initialize(out D: TBox);
begin
  Inc(Serial);
  D.N := Serial * 100;
  WriteLn('Init ', D.N);
end;

class operator TBox.Finalize(var D: TBox);
begin
  WriteLn('Fin ', D.N);
end;

class operator TBox.Assign(var D: TBox; const [ref] S: TBox);
begin
  WriteLn('Assign ', S.N, ' over ', D.N);
  D.N := S.N;
end;

constructor TBox.Create(AN: Integer);
begin
  WriteLn('Create ', AN, ' on ', N);
  N := N + AN;
end;

constructor TOuter.Create(AK: Integer);
begin
  WriteLn('Outer.Create ', AK, ' on ', B.N);
  K := AK;
end;

class operator TQ.Initialize(out D: TQ);
begin
  Inc(Serial);
  D.Z := Serial * 100;
  if RaiseQ then
  begin
    WriteLn('Init Q', D.Z, ' raises');
    raise Exception.Create('boomQ');
  end;
  WriteLn('Init Q', D.Z);
end;

class operator TQ.Finalize(var D: TQ);
begin
  WriteLn('Fin Q', D.Z);
end;

constructor TQ.Create(AZ: Integer);
begin
  WriteLn('QCreate ', AZ);
  Z := Z + AZ;
end;

procedure THolder.SetV(AV: Integer);
begin
  WriteLn('SetV ', AV);
  FV := AV;
end;

function Side(const S: string): Integer;
begin
  WriteLn('Side ', S);
  Result := Length(S);
end;

function Total(const B: TBox): Integer;
begin
  WriteLn('Total ', B.N);
  Result := B.N;
end;

function OTotal(const O: TOuter): Integer;
begin
  WriteLn('OTotal ', O.K, ' ', O.B.N);
  Result := O.K;
end;

function QTotal(const Q: TQ): Integer;
begin
  WriteLn('QTotal ', Q.Z);
  Result := Q.Z;
end;

function MakeBox(K: Integer): TBox;
begin
  WriteLn('MakeBox ', K, ' on ', Result.N);
  Result.N := Result.N + K;
end;

procedure Show(A, B: Integer);
begin
  WriteLn('Show ', A, ' ', B);
end;

function Raiser: Integer;
begin
  WriteLn('Raiser');
  raise Exception.Create('boom');
end;

procedure Calls;
var
  K: Integer;
  B: TBox;
  H: THolder;
begin
  WriteLn('-- call arguments');
  Show(Side('ab'), Total(TBox.Create(5)));
  WriteLn('-- assignment');
  K := Side('abc') + Total(TBox.Create(7));
  WriteLn('K ', K);
  WriteLn('-- WriteLn');
  WriteLn('total ', Total(TBox.Create(5)));
  WriteLn('-- two in one statement');
  Show(Total(TBox.Create(1)), Total(TBox.Create(2)));
  WriteLn('-- nested constructors');
  Show(Side('n'), Total(TBox.Create(Total(TBox.Create(1)) mod 100)));
  WriteLn('-- a record holding one');
  Show(Side('x'), OTotal(TOuter.Create(3)));
  WriteLn('-- Default');
  Show(Side('d'), Total(Default(TBox)));
  WriteLn('-- a constructor as a statement');
  TBox.Create(5);
  WriteLn('-- a local assigned');
  B := TBox.Create(Side('al'));
  WriteLn('B ', B.N);
  WriteLn('-- a global assigned');
  G := TBox.Create(Side('ag'));
  WriteLn('G ', G.N);
  WriteLn('-- a property written');
  H := THolder.Create;
  H.V := Side('p') + Total(TBox.Create(3));
  H.Free;
  WriteLn('-- raise');
  try
    raise Exception.CreateFmt('E %d %d', [Side('e'), Total(TBox.Create(4))]);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- end calls');
end;

function Leave(K: Integer): Integer;
begin
  WriteLn('-- Exit with a value');
  Exit(Side('r') + Total(TBox.Create(K)));
end;

procedure Branches(C: Boolean);
var
  K: Integer;
begin
  WriteLn('-- short circuit ', C);
  if C and (Total(TBox.Create(1)) > 0) then WriteLn('then') else WriteLn('else');
  WriteLn('-- nested statement ', C);
  if Side('cond') > 0 then
    if C then Show(Side('in'), Total(TBox.Create(2)));
  WriteLn('-- case branch ', C);
  case Ord(C) of
    0: K := Total(TBox.Create(3));
    1: K := Side('one');
  end;
  WriteLn('K ', K);
  WriteLn('-- if condition');
  if Total(TBox.Create(1)) > 0 then WriteLn('then');
  WriteLn('-- if condition with else');
  if Total(TBox.Create(3)) < 0 then WriteLn('then') else WriteLn('else');
  WriteLn('-- if condition of a function result');
  if Total(MakeBox(2)) > 0 then WriteLn('then');
  WriteLn('-- case selector');
  case Total(TBox.Create(4)) mod 2 of
    0: WriteLn('even');
    1: WriteLn('odd');
  end;
  WriteLn('-- for bounds');
  for K := Total(TBox.Create(5)) mod 100 - Side('ab') to Total(TBox.Create(5)) mod 100 - Side('a') do
    WriteLn('for ', K);
  WriteLn('-- end branches');
end;

procedure ExitInIf;
begin
  WriteLn('-- Exit in an if');
  if Total(TBox.Create(1)) > 0 then
  begin
    WriteLn('exiting');
    Exit;
  end;
  WriteLn('not here');
end;

procedure Loops;
var
  I: Integer;
begin
  WriteLn('-- while');
  I := 0;
  while Total(TBox.Create(I)) < Side('xxxxxxxx') + 1000000 do
  begin
    WriteLn('body ', I);
    Inc(I);
    if I = 2 then Break;
  end;
  WriteLn('-- for');
  for I := 1 to 2 do
    Show(Side('f'), Total(TBox.Create(I)));
  WriteLn('-- repeat');
  I := 0;
  repeat
    Inc(I);
    WriteLn('rbody ', I);
  until (Total(TBox.Create(I)) > 0) and (I >= 2);
  WriteLn('-- end loops');
end;

procedure Raising;
begin
  WriteLn('-- raising before the call');
  try
    Show(Raiser, Total(TBox.Create(9)));
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- raising in the constructor''s arguments');
  try
    Show(Side('s'), Total(TBox.Create(Side('abc') div (Side('') - Side('')))));
  except
    on E: Exception do WriteLn('caught ', E.ClassName);
  end;
  WriteLn('-- the second temporary''s Initialize raising');
  RaiseQ := True;
  try
    Show(Total(TBox.Create(1)), QTotal(TQ.Create(2)));
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- the first temporary''s Initialize raising');
  try
    Show(QTotal(TQ.Create(3)), Total(TBox.Create(4)));
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  RaiseQ := False;
  WriteLn('-- end raising');
end;

procedure WithStatement;
begin
  WriteLn('-- with');
  with TBox.Create(4) do
  begin
    WriteLn('in with ', N);
    Side('w');
  end;
  WriteLn('-- end with');
end;

procedure InlineVariables;
begin
  WriteLn('-- an inline variable');
  var IV := TBox.Create(Side('iv'));
  WriteLn('IV ', IV.N);
  WriteLn('-- of a type given');
  var IT: TBox := TBox.Create(Side('t'));
  WriteLn('IT ', IT.N);
  WriteLn('-- a constructor in its constructor''s arguments');
  var IW := TBox.Create(Total(TBox.Create(1)) mod 100);
  WriteLn('IW ', IW.N);
  WriteLn('-- of a record holding one');
  var IO := TOuter.Create(Side('o'));
  WriteLn('IO ', IO.K, ' ', IO.B.N);
  WriteLn('-- of a value made otherwise');
  var IX := Side('ix') + Total(TBox.Create(6));
  WriteLn('IX ', IX);
  WriteLn('-- in a block');
  begin
    var IB := TBox.Create(Side('b'));
    WriteLn('IB ', IB.N);
  end;
  WriteLn('-- end inline');
end;

procedure RaisingInline;
begin
  WriteLn('-- an inline variable whose constructor''s argument raises');
  var IR := TBox.Create(Raiser);
  WriteLn('IR ', IR.N);
end;

begin
  Calls;
  Branches(False);
  Branches(True);
  ExitInIf;
  WriteLn(Leave(6));
  Loops;
  Raising;
  WithStatement;
  InlineVariables;
  try
    RaisingInline;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- end');
end.

(* Output:
Init 100
Init 200
-- call arguments
Init 300
Side ab
Create 5 on 300
Total 305
Show 2 305
Fin 305
-- assignment
Init 400
Side abc
Create 7 on 400
Total 407
Fin 407
K 410
-- WriteLn
Init 500
total Create 5 on 500
Total 505
505
Fin 505
-- two in one statement
Init 600
Init 700
Create 1 on 600
Total 601
Create 2 on 700
Total 702
Show 601 702
Fin 702
Fin 601
-- nested constructors
Init 800
Init 900
Side n
Create 1 on 800
Total 801
Create 1 on 900
Total 901
Show 1 901
Fin 901
Fin 801
-- a record holding one
Init 1000
Side x
Outer.Create 3 on 1000
OTotal 3 1000
Show 1 3
Fin 1000
-- Default
Init 1100
Side d
Total 1100
Show 1 1100
Fin 1100
-- a constructor as a statement
Init 1200
Create 5 on 1200
Fin 1205
-- a local assigned
Init 1300
Side al
Create 2 on 1300
Assign 1302 over 200
Fin 1302
B 1302
-- a global assigned
Init 1400
Side ag
Create 2 on 1400
Assign 1402 over 100
Fin 1402
G 1402
-- a property written
Init 1500
Side p
Create 3 on 1500
Total 1503
SetV 1504
Fin 1503
-- raise
Init 1600
Side e
Create 4 on 1600
Total 1604
Fin 1604
caught E 1 1604
-- end calls
Fin 1302
-- short circuit FALSE
Init 1700
Fin 1700
else
-- nested statement FALSE
Side cond
-- case branch FALSE
Init 1800
Create 3 on 1800
Total 1803
Fin 1803
K 1803
-- if condition
Init 1900
Create 1 on 1900
Total 1901
Fin 1901
then
-- if condition with else
Init 2000
Create 3 on 2000
Total 2003
Fin 2003
else
-- if condition of a function result
Init 2100
MakeBox 2 on 2100
Total 2102
Fin 2102
then
-- case selector
Init 2200
Create 4 on 2200
Total 2204
even
Fin 2204
-- for bounds
Init 2300
Init 2400
Create 5 on 2300
Total 2305
Side ab
Create 5 on 2400
Total 2405
Side a
for 3
for 4
Fin 2405
Fin 2305
-- end branches
-- short circuit TRUE
Init 2500
Create 1 on 2500
Total 2501
Fin 2501
then
-- nested statement TRUE
Side cond
Init 2600
Side in
Create 2 on 2600
Total 2602
Show 2 2602
Fin 2602
-- case branch TRUE
Side one
K 3
-- if condition
Init 2700
Create 1 on 2700
Total 2701
Fin 2701
then
-- if condition with else
Init 2800
Create 3 on 2800
Total 2803
Fin 2803
else
-- if condition of a function result
Init 2900
MakeBox 2 on 2900
Total 2902
Fin 2902
then
-- case selector
Init 3000
Create 4 on 3000
Total 3004
even
Fin 3004
-- for bounds
Init 3100
Init 3200
Create 5 on 3100
Total 3105
Side ab
Create 5 on 3200
Total 3205
Side a
for 3
for 4
Fin 3205
Fin 3105
-- end branches
-- Exit in an if
Init 3300
Create 1 on 3300
Total 3301
Fin 3301
exiting
-- Exit with a value
Init 3400
Side r
Create 6 on 3400
Total 3406
Fin 3406
3407
-- while
Init 3500
Create 0 on 3500
Total 3500
Side xxxxxxxx
Fin 3500
body 0
Init 3600
Create 1 on 3600
Total 3601
Side xxxxxxxx
Fin 3601
body 1
-- for
Init 3700
Side f
Create 1 on 3700
Total 3701
Show 1 3701
Fin 3701
Init 3800
Side f
Create 2 on 3800
Total 3802
Show 1 3802
Fin 3802
-- repeat
rbody 1
Init 3900
Create 1 on 3900
Total 3901
Fin 3901
rbody 2
Init 4000
Create 2 on 4000
Total 4002
Fin 4002
-- end loops
-- raising before the call
Init 4100
Raiser
Fin 4100
caught boom
-- raising in the constructor's arguments
Init 4200
Side s
Side abc
Side 
Side 
Fin 4200
caught EDivByZero
-- the second temporary's Initialize raising
Init 4300
Init Q4400 raises
Fin 4300
caught boomQ
-- the first temporary's Initialize raising
Init Q4500 raises
caught boomQ
-- end raising
-- with
Init 4600
Create 4 on 4600
in with 4604
Side w
Fin 4604
-- end with
-- an inline variable
Init 4700
Side iv
Create 2 on 4700
IV 4702
-- of a type given
Init 4800
Side t
Create 1 on 4800
IT 4801
-- a constructor in its constructor's arguments
Init 4900
Init 5000
Create 1 on 5000
Total 5001
Create 1 on 4900
Fin 5001
IW 4901
-- of a record holding one
Init 5100
Side o
Outer.Create 1 on 5100
IO 1 5100
-- of a value made otherwise
Init 5200
Side ix
Create 6 on 5200
Total 5206
Fin 5206
IX 5208
-- in a block
Init 5300
Side b
Create 1 on 5300
IB 5301
Fin 5301
-- end inline
Fin 5100
Fin 4901
Fin 4801
Fin 4702
-- an inline variable whose constructor's argument raises
Init 5400
Raiser
Fin 5400
caught boom
-- end
Fin 1402
*)
