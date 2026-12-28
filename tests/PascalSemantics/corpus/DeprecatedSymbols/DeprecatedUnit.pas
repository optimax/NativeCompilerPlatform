unit DeprecatedUnit;

// The symbols DeprecatedSymbols names, and their uses in their own unit (TO-DO-PAS "Native Pascal: W1000 for a Deprecated
// Symbol").

interface

type
  TOld = Integer deprecated;
  TOldMsg = Integer deprecated 'use TNew';
  TC = class
    procedure M; deprecated;
    procedure M2; deprecated 'use M3';
    function F: Integer; deprecated;
    function G: Integer;
    property P: Integer read F;
    property P2: Integer read G;
  end;
  TRec = record
    X: Integer deprecated;
  end;

const
  K = 1 deprecated;
  K2 = 2 deprecated 'use K3';
  KT: Integer = 3 deprecated;

var
  V: Integer deprecated;
  V2: Integer deprecated 'use V3';
  W: Integer platform;
  X: Integer experimental;
  Y: Integer library;
  Z: Integer experimental library platform deprecated 'all four';

procedure R; deprecated;
procedure R2; deprecated 'use R3';
function RF: Integer; deprecated;
procedure RP; platform;
procedure RE; experimental;
procedure RA; platform; deprecated;
procedure Use;

implementation

procedure TC.M;
begin
end;

procedure TC.M2;
begin
end;

function TC.F: Integer;
begin
  Result := 0;
end;

function TC.G: Integer;
begin
  Result := F;
end;

procedure R;
begin
end;

procedure R2;
begin
end;

function RF: Integer;
begin
  Result := 0;
  if Result <> 0 then
    Result := RF;
end;

procedure RP;
begin
end;

procedure RE;
begin
end;

procedure RA;
begin
end;

procedure Use;
var
  A: TOld;
  C: TC;
begin
  R;
  A := K;
  C := nil;
  C.M;
  A := A + C.P;
  if A = 0 then
    RP;
end;

end.
