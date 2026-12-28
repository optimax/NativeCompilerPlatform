program OverloadDeclarationErrors;

{$APPTYPE CONSOLE}

// Overloads of one key refused as dcc64 37.0 refuses them, and the implementations that find them (TO-DO-PAS "Native
// Pascal: Overload Declaration Errors as dcc64 Reports Them"); dcc64's lines.

type
  TResults = class
    function R(A: Integer): Int64; overload;
    function R(A: Integer): Byte; overload;
    procedure Q(A: Integer); overload;
    function Q(A: Integer): Integer; overload;
  end;

  TOps = record
    X: Integer;
    class operator Add(A, B: TOps): TOps;
    class operator Add(A, B: TOps): Integer;
    class operator Implicit(A: TOps): Integer;
    class operator Implicit(A: TOps): Integer;
    class operator Implicit(A: TOps): Int64;
    class operator Explicit(A: TOps): Byte;
  end;

  IResults = interface
    function Go(A: Integer): Integer; overload;
    function Go(A: Integer): Byte; overload;
  end;

  TAgain = class
    procedure M(A: Integer); overload;
    procedure M(A: string); overload;
    procedure N(A: Integer);
    procedure S(A: Integer);
    function P(A: Integer): Int64;
    function R(A: Integer): Int64;
    function T(A: Integer): Int64;
    F: Integer;
    procedure F;
  end;

  TOrder = class
    procedure M(A: Integer); overload;
    procedure M(A: string); overload;
    function M(A: string): Integer; overload;
  end;

function F(A: Integer): Int64; overload;
begin
  Result := A;
end;

function F(A: Integer): Byte; overload;
begin
  Result := A;
end;

function G(A: Integer): Int64; overload; forward;
function G(A: Integer): Byte; overload; forward;
function G2(A: Integer): Int64; overload; forward;
function G2(A: Integer)
  : Byte;
  overload; forward;
procedure P(A: Integer); overload; forward;
procedure P(A: Integer);
  overload;
  forward;
function H(A: Integer): Int64; overload; forward;

function H(A: Integer):
  Byte; overload;
begin
  Result := A;
end;

function G(A: Integer): Int64;
begin
  Result := A;
end;

function G2(A: Integer): Int64;
begin
  Result := A;
end;

procedure P(A: Integer);
begin
end;

function TResults.R(A: Integer): Int64;
begin
  Result := A;
end;

procedure TResults.Q(A: Integer);
begin
end;

class operator TOps.Add(A, B: TOps): TOps;
begin
  Result.X := A.X + B.X;
end;

class operator TOps.Implicit(A: TOps): Integer;
begin
  Result := A.X;
end;

class operator TOps.Implicit(A: TOps): Integer;
const
  K = 1;
begin
  Result := A.X + K;
end;

class operator TOps.Explicit(A: TOps): Word;
begin
  Result := A.X;
end;

procedure TAgain.M(A: Integer);
begin
end;

procedure TAgain.M(A: Integer);
begin
end;

procedure TAgain.M(A: Boolean);
begin
end;

procedure TAgain.N(A: Integer);
begin
end;

procedure TAgain.N(A: Integer);
var
  X: Integer;
begin
  X := A;
  Writeln(X);
end;

procedure TAgain.N;
begin
end;

procedure TAgain.S(A: Integer);
begin
end;

procedure TAgain.S(
  A: string);
begin
end;

function TAgain.P(A: Integer): Byte;
begin
  Result := A;
end;

function TAgain.R(A: Integer): Int64;
begin
  Result := A;
end;

function TAgain.R(A: Integer): Byte;
begin
  Result := A;
end;

function TAgain.T(A: Integer): Int64; begin Result := A; end;

function TAgain.T(A: Integer): Byte; begin Result := A; end;

procedure TAgain.F;
begin
end;

procedure TOrder.M(A: string);
begin
end;

begin
  Writeln(F(1), G(2), G2(3), H(4));
  P(5);
end.
