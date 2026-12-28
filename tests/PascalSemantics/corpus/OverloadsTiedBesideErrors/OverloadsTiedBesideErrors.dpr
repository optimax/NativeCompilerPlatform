program OverloadsTiedBesideErrors;

{ Overloads ranked beside an argument in error (TO-DO-PAS "Native Pascal: E2251 for Overloads Tied on an Argument in
  Error"), as dcc64 37.0 ranks them: the overloads that take the arguments, the one in error taken as an Integer that is
  no variable, are ranked by the other arguments, that one ranking nothing; two that rank alike on them are ranked by the
  arguments in error taken as that Integer, E2251 where they tie; the one chosen is the call's, its result checked where
  it goes. So of (Integer, Double) and (Double, Integer), OX(Missing, I) takes the second and OX(Missing, Missing) is
  E2251; of (Integer, Integer, Double) and (Double, Double, Integer), OQ(Missing, I, I) is E2251 and OQ(Missing, Missing,
  I) takes the second, where three Integers are E2251. }

{$APPTYPE CONSOLE}

procedure OX(A: Integer; B: Double); overload; begin end;
procedure OX(A: Double; B: Integer); overload; begin end;
procedure OZ(A: Integer; B: Integer); overload; begin end;
procedure OZ(A: Double; B: Integer); overload; begin end;
procedure OQ(A: Integer; B: Integer; C: Double); overload; begin end;
procedure OQ(A: Double; B: Double; C: Integer); overload; begin end;
procedure OW(A: Integer; B: Integer; C: Double); overload; begin end;
procedure OW(A: Double; B: Int64; C: Integer); overload; begin end;
procedure O3(A: Integer; B: Double; C: Integer); overload; begin end;
procedure O3(A: Double; B: Integer; C: Integer); overload; begin end;
procedure OSD(A: Single); overload; begin end;
procedure OSD(A: Double); overload; begin end;
procedure OIR(A: Int64); overload; begin end;
procedure OIR(A: Double); overload; begin end;
procedure OBS(A: Byte); overload; begin end;
procedure OBS(A: ShortInt); overload; begin end;
procedure OVS(A: Variant); overload; begin end;
procedure OVS(A: Double); overload; begin end;
procedure OII(A: Integer); overload; begin end;
procedure OII(A: Cardinal); overload; begin end;
procedure OWC(A: Word); overload; begin end;
procedure OWC(A: Cardinal); overload; begin end;
procedure OUC(A: UInt64); overload; begin end;
procedure OUC(A: Int64); overload; begin end;
procedure OEX(A: Extended); overload; begin end;
procedure OEX(A: Currency); overload; begin end;
function OXF(A: Integer; B: Double): string; overload; begin Result := '' end;
function OXF(A: Double; B: Integer): Integer; overload; begin Result := 0 end;
function OZF(A: Integer; B: Integer): Integer; overload; begin Result := 0 end;
function OZF(A: Double; B: Integer): string; overload; begin Result := '' end;
function OQF(A: Integer; B: Integer; C: Double): string; overload; begin Result := '' end;
function OQF(A: Double; B: Double; C: Integer): Integer; overload; begin Result := 0 end;
function OT(A: Integer): Integer; overload; begin Result := 0 end;
function OT(A: Int64): string; overload; begin Result := '' end;
function OT(A: Double): Double; overload; begin Result := 0 end;
function OSDF(A: Single): Integer; overload; begin Result := 0 end;
function OSDF(A: Double): string; overload; begin Result := '' end;

type
  TC = class
    function M(A: Integer; B: Double): string; overload;
    function M(A: Double; B: Integer): Integer; overload;
  end;

function TC.M(A: Integer; B: Double): string; begin Result := '' end;
function TC.M(A: Double; B: Integer): Integer; begin Result := 0 end;

var
  I: Integer;
  S: string;
  C: TC;
begin
  OX(Missing, Missing);
  OX(Missing, 1);
  OX(1, Missing);
  OX(Missing, I);
  OX(I, Missing);
  OZ(Missing, I);
  OZ(Missing, Missing);
  OQ(Missing, I, I);
  OQ(I, I, Missing);
  OQ(Missing, Missing, I);
  OW(Missing, I, I);
  O3(Missing, Missing, 1);
  O3(Missing, Missing, Missing);
  OSD(Missing);
  OIR(Missing);
  OBS(Missing);
  OVS(Missing);
  OII(Missing);
  OWC(Missing);
  OUC(Missing);
  OEX(Missing);
  S := OXF(Missing, I);
  I := OXF(Missing, I);
  S := OZF(Missing, I);
  I := OZF(Missing, I);
  S := OQF(Missing, Missing, I);
  I := OQF(I, I, Missing);
  S := OXF(Missing, Missing);
  S := OT(Missing);
  I := OT(Missing);
  S := OSDF(Missing);
  S := C.M(Missing, Missing);
  S := C.M(Missing, I);
  WriteLn(OXF(Missing, Missing));
end.
