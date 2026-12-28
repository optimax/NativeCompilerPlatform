program UnmarkedOverloads;

{$APPTYPE CONSOLE}

// A type's methods of one name not all declared overload, in classes, records, interfaces and helpers, as dcc64 37.0
// reports them (TO-DO-PAS "Native Pascal: E2254 for Two Methods of One Name Without overload"): E2254 at a later one
// without overload, E2267 at a later one with it after one without, then E2252 at the token after a declaration of an
// earlier one's key; each refused, E2065 where no implementation finds it. dcc64's lines. Written for these checks.

type
  IShow = interface
    procedure C1;
    procedure C1;
    procedure C2(X: Integer);
    procedure C2(X: string);
  end;

  TC = class
    procedure A1;
    procedure A1(X: Integer);
    procedure A2(X: Integer); overload;
    procedure A2(X: string);
    procedure A3(X: Integer);
    procedure A3(X: string); overload;
    procedure A4;
    function A4: Integer;
    procedure A5; virtual;
    procedure A5; virtual;
    class procedure A6;
    procedure A6;
    procedure B1;
    procedure
      B1
      ;

    procedure B2; procedure B2; procedure B9;
    procedure B3(X: Integer);
    procedure B3(X: Integer); overload;
    function B4(X: Integer): Integer;
    function B4(X: Integer)
      : Integer;
    procedure B5; virtual;
    procedure B5;
      virtual;
    procedure B6; overload;
    procedure B6(X: Integer); overload;
    procedure B6(X: string);
    procedure B7;
    procedure B7; overload;
    procedure B7(X: Integer);
    procedure B8;
    procedure B8; deprecated;
  end;

  TFlood = class
    procedure D1(X: Integer);
    procedure Z1(X: Missing1);              procedure D1(X: string);
    procedure D2(X: Integer);
    procedure D2(X: string); procedure Z2(X: Missing2);
    procedure D3;
procedure D3;Z: Integer;
  end;

  TR = record
    procedure R1;
    procedure R1;
    procedure R2(X: Integer);
    procedure R2(X: string);
  end;

  TH = class helper for TC
    procedure H1;
    procedure H1;
    procedure H2(X: Integer);
    procedure H2(X: string);
  end;

  TRH = record helper for Integer
    procedure E1;
    procedure E1;
  end;

procedure TC.A1; begin end;
procedure TC.A2(X: Integer); begin end;
procedure TC.A3(X: Integer); begin end;
procedure TC.A4; begin end;
procedure TC.A5; begin end;
class procedure TC.A6; begin end;
procedure TC.B1; begin end;
procedure TC.B2; begin end;
procedure TC.B3(X: Integer); begin end;
function TC.B4(X: Integer): Integer; begin Result := 0; end;
procedure TC.B5; begin end;
procedure TC.B6; begin end;
procedure TC.B6(X: Integer); begin end;
procedure TC.B7; begin end;
procedure TC.B8; begin end;
procedure TC.B9; begin end;
procedure TFlood.D1(X: Integer); begin end;
procedure TFlood.D2(X: Integer); begin end;
procedure TFlood.D3; begin end;
procedure TFlood.Z1(X: Missing1); begin end;
procedure TFlood.Z2(X: Missing2); begin end;
procedure TR.R1; begin end;
procedure TR.R2(X: Integer); begin end;
procedure TH.H1; begin end;
procedure TH.H2(X: Integer); begin end;
procedure TRH.E1; begin end;

begin
end.
