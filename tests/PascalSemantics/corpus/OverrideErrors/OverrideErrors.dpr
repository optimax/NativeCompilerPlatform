program OverrideErrors;

// override checked against the method it overrides, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: Overrides of C# Virtual
// Methods", its probes): E2170 for a method that is not virtual, E2352 for a final one, E2037 for other parameters, another
// result, another passing, E2137 for a name no ancestor declares, or where every ancestor's method of the name is an overload of
// other parameters; a parameter's other name is no error.
type
  TBase = class
    procedure Plain;
    procedure V; overload; virtual;
    procedure V(X: Integer); overload; virtual;
    procedure F; virtual;
    function G(X: Integer): Integer; virtual;
    procedure R(var X: Integer); virtual;
    function H: Integer; virtual; abstract;
    procedure N(A: Integer); virtual;
    procedure C(S: string); virtual;
    procedure W; virtual;
  end;

  TMid = class(TBase)
    procedure F; override; final;
  end;

  TD = class(TMid)
    procedure Plain; override;
    procedure F; override;
    function G(X: Double): Integer; override;
    procedure R(X: Integer); override;
    function H: Double; override;
    procedure Missing; override;
    procedure V(S: string); override;
    procedure N(B: Integer); override;
    procedure C(const S: string); override;
    procedure W; override;
  end;

procedure TBase.Plain; begin end;
procedure TBase.V; begin end;
procedure TBase.V(X: Integer); begin end;
procedure TBase.F; begin end;
function TBase.G(X: Integer): Integer; begin Result := X; end;
procedure TBase.R(var X: Integer); begin end;
procedure TBase.N(A: Integer); begin end;
procedure TBase.C(S: string); begin end;
procedure TBase.W; begin end;
procedure TMid.F; begin end;
procedure TD.Plain; begin end;
procedure TD.F; begin end;
function TD.G(X: Double): Integer; begin Result := 0; end;
procedure TD.R(X: Integer); begin end;
function TD.H: Double; begin Result := 0; end;
procedure TD.Missing; begin end;
procedure TD.V(S: string); begin end;
procedure TD.N(B: Integer); begin end;
procedure TD.C(const S: string); begin end;
procedure TD.W; begin end;

begin
end.
