program DeprecatedCalls;

{$APPTYPE CONSOLE}

// Routines' and methods' names warning of their hints, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: W1000 for a
// Deprecated Symbol"): a call's, a procedural value's, an address's, of overloads the one chosen (a call's, a function's
// value's); a method's through an object once, through its type's name twice (a class constant's, a class var's, a class
// method's, a constructor's, a record's static method's), through its unit's name once; inherited M's and a bare
// inherited's; an interface's method's; a property's accessor where the property is declared; an override's of the method
// it overrides, declared deprecated too. A virtual method's call once more at the end of the block that calls it. A
// routine's body leaves out its own warnings and a nested routine's its outer routine's; a method's body does not. dcc64's
// lines. Written for these checks.

uses
  DeprecatedCallUnit;

type
  TProc0 = procedure;
  TC = class
  public
    const CK = 1 deprecated;
    class var CV: Integer deprecated;
    procedure M; virtual; deprecated;
    procedure N; deprecated;
    function F: Integer; deprecated;
    class procedure CM; deprecated;
    class function CF: Integer; deprecated;
    procedure M4; virtual; platform;
    procedure M2;
    procedure Run;
    property P: Integer read F;
  end;
  TD = class(TC)
    procedure M; override;
    procedure M4; override; deprecated;
  end;
  TE = class(TD)
    procedure M; override; deprecated;
  end;
  TRec = record
    class procedure RM; static; deprecated;
    procedure IM; deprecated;
  end;

procedure TC.M;
begin
  N;
end;

procedure TC.N;
begin
end;

function TC.F: Integer;
begin
  Result := 0;
end;

class procedure TC.CM;
begin
end;

class function TC.CF: Integer;
begin
  Result := 0;
end;

procedure TC.M4;
begin
end;

procedure TC.M2;
begin
  M;
end;

procedure TC.Run;
begin
  Self.M;
  TC.CM;
end;

procedure TD.M;
begin
  inherited M;
  inherited;
end;

procedure TD.M4;
begin
end;

procedure TE.M;
begin
end;

class procedure TRec.RM;
begin
end;

procedure TRec.IM;
begin
end;

procedure R; deprecated;
begin
  R;
end;

procedure R2; deprecated;

  procedure Inner;
  begin
    R2;
  end;

begin
  Inner;
end;

procedure R3; overload; deprecated;
begin
end;

procedure R3(X: Integer); overload;
begin
end;

function F3: Integer; overload; deprecated;
begin
  Result := 0;
end;

function F3(X: Integer): Integer; overload;
begin
  Result := X;
end;

procedure Take(P: TProc0);
begin
end;

var
  PP: TProc0;
  C: TC;
  I: Integer;
  RR: TRec;
  B: TBase;
  II: IOld;
begin
  R;
  PP := R;
  PP := @R;
  Take(R);
  R3;
  R3(1);
  I := F3;
  I := I + F3(2);
  C := TC.Create;
  I := I + C.P;
  I := I + C.F;
  I := I + TC.CK;
  I := I + TC.CV;
  I := I + TC.CF;
  TC.CM;
  TRec.RM;
  RR.IM;
  B := TBase.Make;
  TBase.CM2;
  UR;
  DeprecatedCallUnit.UR;
  I := I + DeprecatedCallUnit.UK;
  II := nil;
  if II <> nil then
    II.IM;
  if Assigned(PP) and (B <> nil) then
    WriteLn(I);
end.
