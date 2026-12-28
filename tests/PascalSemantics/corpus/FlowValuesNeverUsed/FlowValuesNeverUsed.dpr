program FlowValuesNeverUsed;

{ H2077 of the values of the variables dcc64 follows (ordinals, reals, pointers, classes)
  that nothing reads, the last first; none of a record, a string or an array.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

type
  TEnum = (eA, eB);
  TRec = record A, B: Integer; end;
  TSmallRec = record A: Byte; end;
  TSet = set of TEnum;
  TBigSet = set of Byte;
  TArr = array[0..1] of Integer;
  TDyn = array of Integer;
  TProc = procedure;
  TMeth = procedure of object;
  TFoo = class end;

procedure P; begin end;

procedure Types;
var
  I: Integer; I64: Int64; B: Byte; W: Word; C: Char; AC: AnsiChar; Bo: Boolean;
  E: TEnum; D: Double; Sg: Single; Ex: Extended; Cu: Currency; Co: Comp;
  Pt: Pointer; PI: PInteger; O: TObject; F: TFoo; Cls: TClass;
  R: TRec; SR: TSmallRec; St: TSet; BS: TBigSet; A: TArr; Dy: TDyn;
  S: string; SS: ShortString; AS1: AnsiString; WS: WideString;
  V: Variant; Intf: IInterface; Pr: TProc; NI: NativeInt;
begin
  I := 1; I64 := 2; B := 3; W := 4; C := 'c'; AC := 'a'; Bo := True;
  E := eB; D := 1.5; Sg := 2.5; Ex := 3.5; Cu := 4.5; Co := 5;
  Pt := nil; PI := nil; O := nil; F := nil; Cls := nil;
  R.A := 1; SR.A := 1; St := [eA]; BS := [1]; A[0] := 1; Dy := nil;
  S := 'x'; SS := 'y'; AS1 := 'z'; WS := 'w';
  V := 1; Intf := nil; Pr := P; NI := 7;
end;

procedure WholeRecords;
var
  R, R2: TRec; SR, SR2: TSmallRec; A, A2: TArr;
begin
  R2.A := 1; R2.B := 2;
  R := R2;
  SR2.A := 1;
  SR := SR2;
  A2[0] := 1; A2[1] := 2;
  A := A2;
end;

begin
  Types;
  WholeRecords;
end.
