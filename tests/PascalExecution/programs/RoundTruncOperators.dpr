program RoundTruncOperators;

// Round and Trunc of a record's own class operators and of a Variant, as dcc64 37.0 compiles them (TO-DO-PAS "Native
// Pascal: Round and Trunc of a Record's Own Operator, and of a Variant"): Round(R) and Trunc(R) call the record's operator,
// their type its result's, whatever it is (an Int64, an Integer, a Double, the record, a string, an interface), a call as a
// statement too, its result kept until the routine ends as another class operator's; Round(V) and Trunc(V) an Int64 of
// the variant's value as a Double (a half to the even neighbour), Null and text no number EVariantTypeCastError.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRL = record
    X: Double;
    class operator Round(const A: TRL): Int64;
    class operator Trunc(const A: TRL): Int64;
  end;
  TRI = record
    X: Double;
    class operator Round(const A: TRI): Integer;
    class operator Trunc(const A: TRI): Integer;
  end;
  TRD = record
    X: Double;
    class operator Round(const A: TRD): Double;
    class operator Trunc(const A: TRD): Double;
  end;
  TRR = record
    X: Double;
    class operator Round(const A: TRR): TRR;
    class operator Trunc(const A: TRR): TRR;
  end;
  TRS = record
    X: Double;
    class operator Round(const A: TRS): string;
    class operator Trunc(A: TRS): string;
  end;
  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;
  TRN = record
    X: Integer;
    class operator Round(const A: TRN): IInterface;
    class operator Trunc(const A: TRN): IInterface;
    class operator Negative(const A: TRN): IInterface;
  end;

class operator TRL.Round(const A: TRL): Int64; begin Write('[TRL.Round] '); Result := System.Round(A.X); end;
class operator TRL.Trunc(const A: TRL): Int64; begin Write('[TRL.Trunc] '); Result := System.Trunc(A.X); end;
class operator TRI.Round(const A: TRI): Integer; begin Write('[TRI.Round] '); Result := System.Round(A.X); end;
class operator TRI.Trunc(const A: TRI): Integer; begin Write('[TRI.Trunc] '); Result := System.Trunc(A.X); end;
class operator TRD.Round(const A: TRD): Double; begin Write('[TRD.Round] '); Result := System.Round(A.X) + 0.25; end;
class operator TRD.Trunc(const A: TRD): Double; begin Write('[TRD.Trunc] '); Result := System.Trunc(A.X) + 0.5; end;
class operator TRR.Round(const A: TRR): TRR; begin Write('[TRR.Round] '); Result.X := System.Round(A.X); end;
class operator TRR.Trunc(const A: TRR): TRR; begin Write('[TRR.Trunc] '); Result.X := System.Trunc(A.X); end;
class operator TRS.Round(const A: TRS): string; begin Write('[TRS.Round] '); Result := 'round ' + FloatToStr(A.X); end;
class operator TRS.Trunc(A: TRS): string; begin Write('[TRS.Trunc] '); Result := 'trunc ' + FloatToStr(A.X); end;

constructor TNoisy.Create(const AName: string); begin Name := AName; WriteLn('  made ', Name); end;
destructor TNoisy.Destroy; begin WriteLn('  freed ', Name); inherited; end;

class operator TRN.Round(const A: TRN): IInterface; begin Result := TNoisy.Create('round ' + IntToStr(A.X)); end;
class operator TRN.Trunc(const A: TRN): IInterface; begin Result := TNoisy.Create('trunc ' + IntToStr(A.X)); end;
class operator TRN.Negative(const A: TRN): IInterface; begin Result := TNoisy.Create('negative ' + IntToStr(A.X)); end;

procedure Which(X: Integer); overload; begin WriteLn('Integer ', X); end;
procedure Which(X: Int64); overload; begin WriteLn('Int64 ', X); end;
procedure Which(X: Double); overload; begin WriteLn('Double ', X:0:3); end;
procedure Which(X: Extended); overload; begin WriteLn('Extended ', X:0:3); end;
procedure Which(const X: Variant); overload; begin WriteLn('Variant ', VarToStr(X)); end;
procedure Which(const X: string); overload; begin WriteLn('string ', X); end;
procedure Which(const X: TRR); overload; begin WriteLn('TRR ', X.X:0:3); end;

procedure Use(const I: IInterface); begin WriteLn('  use'); end;

procedure Kept;
var
  R: TRN;
  I: IInterface;
begin
  R.X := 1;
  WriteLn('statement');
  Round(R);
  WriteLn('argument');
  Use(Trunc(R));
  WriteLn('negative argument');
  Use(-R);
  WriteLn('assigned');
  I := Round(R);
  WriteLn('cleared');
  I := nil;
  WriteLn('end');
end;

var
  RL: TRL; RI: TRI; RD: TRD; RR: TRR; RS: TRS; V: Variant; O: OleVariant; I: Integer; L: Int64; S: string;
begin
  RL.X := -2.5; RI.X := 3.5; RD.X := 2.75; RR.X := -7.5; RS.X := 1.5;
  Which(Round(RL)); Which(Trunc(RL));
  Which(Round(RI)); Which(Trunc(RI));
  Which(Round(RD)); Which(Trunc(RD));
  Which(Round(RR)); Which(Trunc(RR));
  Which(Round(RS)); Which(Trunc(RS));
  WriteLn(SizeOf(Round(RI)), ' ', SizeOf(Trunc(RD)), ' ', SizeOf(Round(RR)));
  I := Round(RI) + Trunc(RI);
  L := Round(RL) * 10;
  S := Trunc(RS) + '!';
  WriteLn(I, ' ', L, ' ', S, ' ', Round(RR).X:0:1);
  Round(RL);
  (Trunc(RS));
  WriteLn;
  WriteLn('Variants');
  V := 2.5; Which(Round(V)); Which(Trunc(V));
  V := 3.5; Which(Round(V)); Which(Trunc(V));
  V := -2.5; Which(Round(V)); Which(Trunc(V));
  V := -3.7; Which(Round(V)); Which(Trunc(V));
  V := '4.5'; Which(Round(V)); Which(Trunc(V));
  V := True; Which(Round(V)); Which(Trunc(V));
  V := 7; Which(Round(V)); Which(Trunc(V));
  V := 5000000000.6; Which(Round(V)); Which(Trunc(V));
  V := Unassigned; Which(Round(V)); Which(Trunc(V));
  O := 9.5; Which(Round(O)); Which(Trunc(O));
  V := 6.5; I := Round(V) + Trunc(V); WriteLn(I);
  try V := Null; Which(Round(V)); except on E: Exception do WriteLn(E.ClassName, ': ', E.Message); end;
  try V := 'x'; Which(Trunc(V)); except on E: Exception do WriteLn(E.ClassName, ': ', E.Message); end;
  WriteLn('Kept');
  Kept;
  WriteLn('after');
end.

(* Output:
[TRL.Round] Int64 -2
[TRL.Trunc] Int64 -2
[TRI.Round] Integer 4
[TRI.Trunc] Integer 3
[TRD.Round] Double 3.250
[TRD.Trunc] Double 2.500
[TRR.Round] TRR -8.000
[TRR.Trunc] TRR -7.000
[TRS.Round] string round 1.5
[TRS.Trunc] string trunc 1.5
4 8 8
[TRI.Round] [TRI.Trunc] [TRL.Round] [TRS.Trunc] 7 -20 trunc 1.5! [TRR.Round] -8.0
[TRL.Round] [TRS.Trunc] 
Variants
Int64 2
Int64 2
Int64 4
Int64 3
Int64 -2
Int64 -2
Int64 -4
Int64 -3
Int64 4
Int64 4
Int64 -1
Int64 -1
Int64 7
Int64 7
Int64 5000000001
Int64 5000000000
Int64 0
Int64 0
Int64 10
Int64 9
12
EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
Kept
statement
  made round 1
argument
  made trunc 1
  use
negative argument
  made negative 1
  use
assigned
  made round 1
cleared
  freed round 1
end
  freed round 1
  freed negative 1
  freed trunc 1
after
*)
