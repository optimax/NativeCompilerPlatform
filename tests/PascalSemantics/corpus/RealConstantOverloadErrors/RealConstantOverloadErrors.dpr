program RealConstantOverloadErrors;

{$APPTYPE CONSOLE}

{ A real constant among overloads of Single, Double and Currency without an Extended one, as dcc64 37.0 refuses it
  (TO-DO-PAS "Native Pascal: A Real Constant and a Generic Class's Self Among Overloads, as dcc64", its probes): a real
  constant is an Extended, which takes an Extended overload (TStringBuilder's), and else ties a Double with a Currency
  (E2251), in either order, by value or const, a routine's or a method's; an integer constant ties a Single with a
  Currency; a Comp ties an Extended with a Currency (TStringBuilder.Append(C) and Insert(0, C) too). In a generic class's
  method, Self given to overloads none of whose types it converts to (a string and an Integer) is E2250. dcc64's lines.
  Written for these checks. }

uses
  System.SysUtils;

type
  TC = class
    function A(const V: Single): TC; overload;
    function A(const V: Double): TC; overload;
    function A(const V: Currency): TC; overload;
  end;
  TBox<T> = class
    procedure Go;
  end;

procedure F(const V: Single); overload; begin end;
procedure F(const V: Double); overload; begin end;
procedure F(const V: Currency); overload; begin end;

procedure H(V: Currency); overload; begin end;
procedure H(V: Double); overload; begin end;
procedure H(V: Single); overload; begin end;

procedure J(V: Double); overload; begin end;
procedure J(V: Currency); overload; begin end;

procedure K(V: Single); overload; begin end;
procedure K(V: Currency); overload; begin end;

procedure X(const V: Currency); overload; begin end;
procedure X(const V: Extended); overload; begin end;

procedure S(const V: string); overload; begin end;
procedure S(V: Integer); overload; begin end;

function TC.A(const V: Single): TC; begin Result := Self; end;
function TC.A(const V: Double): TC; begin Result := Self; end;
function TC.A(const V: Currency): TC; begin Result := Self; end;

procedure TBox<T>.Go;
begin
  S(Self);
end;

var
  C: Comp;
  O: TC;
  SB: TStringBuilder;
begin
  C := 5;
  O := TC.Create;
  SB := TStringBuilder.Create;
  F(0.1);
  F(1);
  H(1.5);
  J(0.1);
  K(2.5);
  O.A(0.1);
  X(C);
  SB.Append(C);
  SB.Insert(0, C);
  SB.Append(0.1);
  X(0.1);
end.
