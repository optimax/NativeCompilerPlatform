unit ParameterNamesUnit;

// Implementations whose headings give other parameter names, modifiers or default values than their declarations', in a
// unit's interface and implementation, after forward and in methods, as dcc64 37.0 reports them: E2037, the body bound with
// the declaration's parameters and result (TO-DO-PAS "Native Pascal: E2037 for an Implementation's Parameter Names Other
// Than Its Declaration's"); dcc64's lines. Written for these checks.

interface

procedure F(A: Integer);
procedure G(const A: string);
function H(A: Integer): Int64;
procedure K(A: Integer = 1);
procedure N(A: Integer); overload;
procedure N(A: string); overload;
procedure S(A: Integer);
procedure E(A: Integer);
procedure L(var A: Integer);

type
  TC = class
    procedure M1(A: Integer);
    procedure M2(const A: Integer);
    function M3(A: Integer): Int64;
    procedure M4(A: Integer; B: string);
    procedure M5(A: Integer = 1);
    procedure M6(A: Integer); overload;
    procedure M6(A: string); overload;
    class procedure M7(A: Integer);
    constructor Create(A: Integer);
    procedure M8(A: Integer); virtual;
    procedure M9(A: Integer = 1);
    procedure M10(A: Integer);
    procedure M11(const A: Integer); overload;
    procedure M11(A: string); overload;
    procedure M12(A: Integer); overload;
    procedure M12(A: string); overload;
  end;

  TD = class(TC)
    procedure M8(B: Integer); override;
  end;

  TR = record
    procedure M1(A: Integer);
    class operator Add(A, B: TR): TR;
  end;

  TKeys = class
    procedure P1(A: Integer); overload;
    procedure P1(const A: Integer); overload;
    procedure P2(A: Integer); overload;
    procedure P2(var A: Integer); overload;
    procedure P3(var A: Integer); overload;
    procedure P3(out A: Integer); overload;
  end;

implementation

procedure F(B: Integer);
begin
  Writeln(B);
end;

procedure G(A: string);
begin
  A := 'x';
end;

function H(A: Integer): Byte;
begin
  Result := 300;
end;

procedure K(A: Integer = 2);
begin
end;

procedure N(B: Integer);
begin
  Writeln(B);
end;

procedure N(B: string);
begin
  Writeln(B);
end;

procedure S;
begin
  Writeln(A);
end;

procedure E(B: Integer); external 'kernel32.dll' name 'Sleep';

procedure L(var a: Integer);
begin
  Writeln(a);
end;

procedure FF(A: Integer); forward;
procedure FG(A, B: Integer); forward;
procedure FH(const A: Integer); forward;
procedure FK1(A: Integer = 1); forward;
procedure FK2(A: Integer = 1); forward;
procedure FK3(A: Integer); forward;
procedure FK4(A: Integer = 1); forward;
procedure FG1(A, B: Integer); forward;
procedure FG2(A: Longint); forward;
procedure FG3(A: Integer; B: string = 'x'); forward;
procedure FG4(const A: string); forward;
procedure FG5(out A: Integer); forward;
procedure FT4(A: Integer; B: string); forward;
procedure FO(const A: Integer); overload; forward;
procedure FO(A: string); overload; forward;
procedure FP(A: Integer); forward;

procedure FF(B: Integer);
begin
  Writeln(B);
end;

procedure FG(A, C: Integer);
begin
  Writeln(A, C);
end;

procedure FH(B: Integer);
begin
end;

procedure FK1(A: Integer);
begin
end;

procedure FK2(A: Integer = 1);
begin
end;

procedure FK3(A: Integer = 1);
begin
end;

procedure FK4(A: Integer = 0 + 1);
begin
end;

procedure FG1(A: Integer; B: Integer);
begin
end;

procedure FG2(A: Integer);
begin
end;

procedure FG3(A: Integer; B: string);
begin
end;

procedure FG4(const [Ref] A: string);
begin
end;

procedure FG5(var A: Integer);
begin
end;

procedure FT4(B: Integer; A: string);
begin
  B := 'x';
end;

procedure FO(A: Integer);
begin
  A := 1;
end;

procedure FO(A: string);
begin
end;

procedure FP(
  B: Integer
  );
begin
  Writeln(B);
end;

procedure TC.M1(B: Integer);
begin
  Writeln(B);
end;

procedure TC.M2(A: Integer);
begin
  A := 5;
end;

function TC.M3(A: Integer): Byte;
begin
  Result := 300;
end;

procedure TC.M4(B: Integer; A: string);
begin
  B := 'x';
end;

procedure TC.M5(A: Integer = 2);
begin
end;

procedure TC.M6(B: Integer);
begin
  Writeln(B);
end;

procedure TC.M6(B: string);
begin
  Writeln(B);
end;

class procedure TC.M7(B: Integer);
begin
  Writeln(B);
end;

constructor TC.Create(B: Integer);
begin
  Writeln(B);
end;

procedure TC.M8(B: Integer);
begin
  Writeln(B);
end;

procedure TC.M9(A: Integer);
begin
end;

procedure TC.M10(A: Integer = 1);
begin
end;

procedure TC.M11(A: Integer);
begin
  A := 1;
end;

procedure TC.M11(A: string);
begin
end;

procedure TC.M12(var A: Integer);
begin
  A := 1;
end;

procedure TC.M12(A: string);
begin
end;

procedure TD.M8(B: Integer);
begin
end;

procedure TR.M1(B: Integer);
begin
  Writeln(B);
end;

class operator TR.Add(X, Y: TR): TR;
begin
  Writeln(X.Y);
end;

procedure TKeys.P1(A: Integer);
begin
end;

procedure TKeys.P2(A: Integer);
begin
end;

procedure TKeys.P3(var A: Integer);
begin
end;

end.
