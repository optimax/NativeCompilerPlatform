program ObjectMemberNames;
{ An old-style object type's method's own names that are a member of its type or of an ancestor (TO-DO-PAS "Native
  Pascal: A Method's Parameter or Result Named as Its Object's Member"), on dcc64 37.0's lines and with its codes: a
  parameter named as a field, a property, a method, a constant or a nested type, the type's own or an ancestor's, of a
  method, a constructor or a class method, and a function's Result where the type has a member Result (a field, its
  ancestor's, a method), are E2004 at the token after the implementation's heading, where dcc64 declares them, a second
  at that place left out by its flood control (F2's X and Result); a local variable, constant, type, label or routine,
  an inline variable and a for var loop's variable named so are E2004 at the name. A routine nested in a method declares
  such names, as a class's and a record's methods do. Each is declared all the same: the string parameter and local X
  beside the Integer field X take a string. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = object
    BF: Integer;
    procedure BM;
  end;

  TObj = object(TBase)
  const
    K = 1;
  type
    TN = Integer;
  var
    X, Result: Integer;
    property PX: Integer read X;
    procedure M1(X: string);
    procedure M2(PX: Integer);
    procedure M3(BF: Integer);
    procedure M4(BM: Integer);
    procedure M5(M1: Integer);
    procedure M6(K: Integer);
    procedure M7(TN: Integer);
    constructor Init(X: Integer);
    class procedure C(X: Integer);
    function F1: Integer;
    function F2(X: Integer): Integer;
    procedure P;
    procedure L1;
    procedure L2;
    procedure L3;
    procedure L4;
    procedure L5;
    procedure L6;
    procedure L7;
    procedure N;
  end;

  TResultBase = object
    Result: Integer;
  end;

  TResultDer = object(TResultBase)
    function F: Integer;
  end;

  TResultMethod = object
    function Result: Integer;
    function F: Integer;
  end;

  TClass = class
    X, Result: Integer;
    procedure M(X: Integer);
    function F: Integer;
  end;

  TRec = record
    X, Result: Integer;
    procedure M(X: Integer);
    function F: Integer;
  end;

procedure TBase.BM; begin end;

procedure TObj.M1(X: string);
begin
  X := 'a';
end;

procedure TObj.M2(
  PX: Integer);
begin
end;

procedure TObj.M3(BF: Integer);
begin
end;

procedure TObj.M4(BM: Integer);
begin
end;

procedure TObj.M5(M1: Integer);
begin
end;

procedure TObj.M6(K: Integer);
begin
end;

procedure TObj.M7(TN: Integer);
begin
end;

constructor TObj.Init(X: Integer);
begin
end;

class procedure TObj.C(X: Integer);
begin
end;

function TObj.F1: Integer;
const
  KF = 2;
begin
  F1 := KF;
end;

function TObj.F2(X: Integer): Integer;
begin
  F2 := 0;
end;

procedure TObj.P;
begin
end;

procedure TObj.L1;
var
  X: string;
begin
  X := 'b';
end;

procedure TObj.L2;
const
  Result = 5;
begin
end;

procedure TObj.L3;
type
  TN = Byte;
begin
end;

procedure TObj.L4;
label
  PX;
begin
  goto PX;
  PX:
end;

procedure TObj.L5;
  procedure BM;
  begin
  end;
begin
end;

procedure TObj.L6;
begin
  var X := 5;
  WriteLn(X);
end;

procedure TObj.L7;
begin
  for var BF := 1 to 2 do WriteLn(BF);
end;

procedure TObj.N;
  procedure Inner(X: Integer);
  var
    Result: Integer;
  begin
    Result := X;
  end;
begin
  Inner(1);
end;

function TResultDer.F: Integer;
begin
  F := 0;
end;

function TResultMethod.Result: Integer;
begin
  Result := 0;
end;

function TResultMethod.F: Integer;
begin
  F := 0;
end;

procedure TClass.M(X: Integer);
begin
end;

function TClass.F: Integer;
begin
  F := 0;
end;

procedure TRec.M(X: Integer);
begin
end;

function TRec.F: Integer;
begin
  F := 0;
end;

begin
end.
