program NativeIntProceduralErrors;

{$APPTYPE CONSOLE}

{ Procedural values of a type that names NativeInt and of one that names Int64 where dcc64 37.0 takes them as one type on Win64
  and where it does not (TO-DO-PAS "Native Pascal: A Procedural Value Assigned to a Variable of NativeInt's Other Type", its
  probes), each error on dcc64's line: a value of one assigned to a variable of the other, given to a value or const parameter
  of it, a field and a result, a plain procedural value, a method pointer and a reference to type, NativeUInt and UInt64, a
  TArray<NativeInt> and an open array of NativeInt, no error; given to a var or out parameter of the other, E2033, as of two
  types of one signature declared apart; two functions' results of two reference to types compared, E2010 naming them, of
  NativeInt's other type and of one signature declared apart alike. }

type
  TFI = function(X: Int64): Int64;
  TFN = function(X: NativeInt): NativeInt;
  TFI2 = function(X: Int64): Int64;
  TFU = function(X: UInt64): UInt64;
  TFNU = function(X: NativeUInt): NativeUInt;
  TAI = function(const A: TArray<Int64>): TArray<Int64>;
  TAN = function(const A: TArray<NativeInt>): TArray<NativeInt>;
  TOpI = function(const A: array of Int64): Int64;
  TOpN = function(const A: array of NativeInt): Int64;
  TMI = function(X: Int64): Int64 of object;
  TMN = function(X: NativeInt): NativeInt of object;
  TRI = reference to function(X: Int64): Int64;
  TRI2 = reference to function(X: Int64): Int64;
  TRN = reference to function(X: NativeInt): NativeInt;

  TRec = record
    F: TFI;
    M: TMI;
  end;

procedure TakeI(F: TFI); begin end;
procedure TakeConstI(const F: TFI); begin end;
procedure TakeRI(R: TRI); begin end;
procedure SetVarI(var F: TFI); begin end;
procedure SetOutI(out F: TFI); begin end;
procedure SetVarI2(var F: TFI2); begin end;
procedure SetVarMI(var M: TMI); begin end;
procedure SetVarRI(var R: TRI); begin end;

var
  PI: TFI; PN: TFN; PU: TFU; PNU: TFNU; PAI: TAI; PAN: TAN; POpI: TOpI; POpN: TOpN;
  MI: TMI; MN: TMN; RI: TRI; RI2: TRI2; RN: TRN; R: TRec;

function GetI: TFI; begin Result := PN; end;
function GetRI: TRI; begin Result := RN; end;
function GetRI2: TRI2; begin Result := RI2; end;
function GetRN: TRN; begin Result := RI; end;

begin
  PI := PN;
  PN := PI;
  PU := PNU;
  PNU := PU;
  PAI := PAN;
  POpN := POpI;
  MI := MN;
  RN := RI;
  RI := PN;
  RI := MN;
  R.F := PN;
  R.M := MN;
  TakeI(PN);
  TakeConstI(PN);
  TakeRI(RN);
  SetVarI(PN);
  SetOutI(PN);
  SetVarI2(PI);
  SetVarMI(MN);
  SetVarRI(RN);
  WriteLn(GetRI = GetRN);
  WriteLn(GetRN <> GetRI);
  WriteLn(GetRI = GetRI2);
  WriteLn(GetRI = GetRI);
  WriteLn(@PI = @PN, ' ', @MI = @MN);
end.
