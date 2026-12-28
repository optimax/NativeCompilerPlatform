program ParamCountAndParamStrErrors;

{ ParamCount and ParamStr as System's ordinary functions (TO-DO-PAS "Native Pascal: ParamCount Given as a Procedural
  Value"), as dcc64 37.0 reports them: an argument of another type E2010, too many E2034, ParamStr named without its
  argument E2035 where a value is wanted, a procedural type of another signature E2009 or E2010 as for any function,
  ParamCount's call where no procedural type takes it (TakeOv(ParamCount) of an Integer's overload, an open array of
  Integers), ParamStr's value where its overload of a procedural type takes it; neither assigned to (E2064). }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TP = procedure;
  TS = function(Index: Integer): string;
  TSC = function(const Index: Integer): string;
  TSI = function(Index: Int64): string;
  TFS = function: string;
  TMF = function: Integer of object;
  TRec = record X: Integer; end;

procedure TakeOv(F: TF); overload; begin end;
procedure TakeOv(N: Integer); overload; begin end;
procedure TakeOvS(F: TS); overload; begin end;
procedure TakeOvS(S: string); overload; begin end;
procedure TakeI(N: Integer); begin end;
procedure TakeStr(S: string); begin end;
procedure TakeVar(var N: Integer); begin end;
procedure TakeP(P: TP); begin end;
procedure TakeOA(const A: array of Integer); begin end;
procedure TakeOS(const A: array of string); begin end;
procedure TakeAC(const A: array of const); begin end;

procedure Q; begin end;

var
  AF: TArray<TF>;
  F: TF;
  P: TP;
  S: TS;
  SC: TSC;
  SI: TSI;
  FS: TFS;
  MF: TMF;
  I: Integer;
  Str: string;
  R: TRec;
  Ptr: Pointer;
  D: Double;
begin
  Str := ParamStr(1.5);
  Str := ParamStr('a');
  I := ParamCount(1);
  Str := ParamStr(1, 2);
  Str := ParamStr;
  I := ParamStr;
  Str := ParamCount;
  P := ParamCount;
  SC := ParamStr;
  SI := ParamStr;
  FS := ParamCount;
  MF := ParamCount;
  R := ParamCount;
  R := ParamStr;
  TakeOv(ParamCount);
  TakeOvS(ParamStr);
  TakeI(ParamStr);
  TakeStr(ParamCount);
  TakeVar(ParamCount);
  TakeP(ParamCount);
  TakeOA([ParamCount]);
  TakeOS([ParamCount]);
  TakeAC([ParamCount, ParamStr(0)]);
  Ptr := @ParamStr;
  Ptr := @ParamCount;
  if ParamStr = '' then WriteLn;
  WriteLn(ParamStr);
  I := System.ParamCount;
  Str := System.ParamStr(0);
  Str := ParamStr(Q);
  Str := ParamStr(Q());
  D := ParamCount / 2;
  I := ParamCount + ParamStr;
  ParamCount;
  ParamStr(0);
  ParamCount := 3;
  I := Length(ParamStr);
  I := Ord(ParamCount);
  Inc(ParamCount);
  AF := [ParamCount];
end.
