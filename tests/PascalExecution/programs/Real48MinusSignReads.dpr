program Real48MinusSignReads;
{ A real given to a Real48 as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Real48 Read From a Minus Sign Alone, as
  dcc64"): a value below Real48's range keeps its sign bit and its rounded fraction with the exponent's byte 0, which
  reads back as 0, so that -0 read by Read, Val or StrToFloat, a word of a minus sign alone (-, -., -e, -x before a space,
  at the file's end or at a line's end), and a Double or an Extended of -0 given to a Real48 leave its bytes 000000000080,
  and -1e-40 00BB3B31618B; a constant below the range, which dcc64 converts as it compiles, leaves 000000000000 (-0.0,
  -1e-40, a typed constant's). The bytes are read in the routine that holds the variable. The output is dcc64's. }

{$APPTYPE CONSOLE}
{$I-}

uses
  System.SysUtils, System.IOUtils;

var
  Root, FileName: string;
  F: TextFile;

function Bytes(const P: PByte): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to 5 do
    Result := Result + IntToHex(P[I], 2);
end;

procedure Prepare(const Text: string);
begin
  TFile.WriteAllBytes(FileName, TEncoding.ANSI.GetBytes(Text));
  AssignFile(F, FileName);
  Reset(F);
end;

function Rest(R: Integer): string;
var
  S: string;
begin
  Read(F, S);
  CloseFile(F);
  if IOResult <> 0 then
    S := S + '!';
  Result := ':' + IntToStr(R) + '[' + S + ']';
end;

function TryRead(const Text: string): string;
var
  V: Real48;
begin
  Prepare(Text);
  V := 77;
  Read(F, V);
  Result := Bytes(@V) + Rest(IOResult);
end;

function TryVal(const Text: string): string;
var
  V: Real48;
  Code: Integer;
begin
  V := 77;
  Val(Text, V, Code);
  Result := Bytes(@V) + ' code ' + IntToStr(Code);
end;

function TryStrToFloat(const Text: string): string;
var
  V: Real48;
begin
  V := 77;
  try
    V := StrToFloat(Text, TFormatSettings.Invariant);
    Result := '';
  except
    on E: Exception do
      Result := E.ClassName + ' ';
  end;
  Result := Result + Bytes(@V);
end;

procedure Assignments;
var
  R: Real48;
  D: Double;
  E: Extended;
  C: Currency;
begin
  D := 0;
  D := -D;
  R := D;
  WriteLn('R := D of -0 ', Bytes(@R));
  E := 0;
  E := -E;
  R := E;
  WriteLn('R := E of -0 ', Bytes(@R));
  D := 1e-40;
  R := -D;
  WriteLn('R := -1e-40 ', Bytes(@R));
  D := 1e-39;
  R := D;
  WriteLn('R := 1e-39 ', Bytes(@R));
  D := 3e-39;
  R := D;
  WriteLn('R := 3e-39 ', Bytes(@R));
  D := 0.5;
  R := D;
  WriteLn('R := 0.5 ', Bytes(@R));
  R := 1;
  R := R * D - R * D;
  WriteLn('R := R * D - R * D ', Bytes(@R));
  C := 0;
  R := -C;
  WriteLn('R := -C ', Bytes(@R));
  D := 0;
  R := 1;
  R := -R * D;
  WriteLn('R := -R * D of 0 ', Bytes(@R));
end;

const
  TR: Real48 = -0.0;
  TS: Real48 = -1e-40;
  KN = -0.0;

procedure Constants;
var
  R: Real48;
begin
  R := 1e-40;
  WriteLn('R := 1e-40 ', Bytes(@R));
  R := -1e-40;
  WriteLn('R := -1e-40 ', Bytes(@R));
  R := 3e-39;
  WriteLn('R := 3e-39 ', Bytes(@R));
  R := -0.0;
  WriteLn('R := -0.0 ', Bytes(@R));
  R := KN;
  WriteLn('R := KN ', Bytes(@R));
  WriteLn('TR ', Bytes(@TR), ' TS ', Bytes(@TS));
end;

const
  Small: array[0..13] of Double = (1e-38, 2.9e-39, 2.93e-39, 2.94e-39, 1e-50, 1e-300, 5e-324, 2.2250738585072014e-308,
    -1e-100, 1.5e-39, 1e-45, -2.938735877055719e-39, 1.4693679385278594e-39, 7e-40);

procedure SmallValues;
var
  R: Real48;
  D: Double;
  I: Integer;
begin
  for I := Low(Small) to High(Small) do
  begin
    D := Small[I];
    R := D;
    WriteLn(I, ' ', Bytes(@R), ' ', IntToHex(PInt64(@D)^, 16));
  end;
end;

procedure ReadBack(const Name: string; B0, B1, B2, B3, B4, B5: Byte);
var
  R: Real48;
  P: PByte;
  D: Double;
begin
  P := @R;
  P[0] := B0;
  P[1] := B1;
  P[2] := B2;
  P[3] := B3;
  P[4] := B4;
  P[5] := B5;
  D := R;
  WriteLn(Name, ' D=', IntToHex(PInt64(@D)^, 16), ' ', FloatToStr(D, TFormatSettings.Invariant));
end;

const
  Words: array[0..15] of string = ('-', '-.', '-e', '-x', '-0', '0', '-.5', '+', '.', '-$', '-0.0', '-e5', '--5', '-.e',
    '-1e-40', '-1e-39');
var
  W: string;
begin
  try
    Root := TPath.Combine(TPath.GetTempPath, 'npas-r48-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
    TDirectory.CreateDirectory(Root);
    FileName := TPath.Combine(Root, 'r.txt');
    try
      for W in Words do
        WriteLn('Read <', W, ' Z> ', TryRead(W + ' Z'));
      WriteLn('Read <-> at the end ', TryRead('-'));
      WriteLn('Read <-> at a line''s end ', TryRead('-'#13#10'Z'));
      WriteLn('Read <-.> at the end ', TryRead('-.'));
    finally
      TDirectory.Delete(Root, True);
    end;
    for W in Words do
      WriteLn('Val <', W, '> ', TryVal(W));
    for W in Words do
      WriteLn('StrToFloat <', W, '> ', TryStrToFloat(W));
    Assignments;
    Constants;
    SmallValues;
    ReadBack('-0', 0, 0, 0, 0, 0, $80);
    ReadBack('0 with a fraction', 0, $BB, $3B, $31, $61, $8B);
    ReadBack('-1', $81, 0, 0, 0, 0, $80);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
Read <- Z> 000000000080:106[ Z]
Read <-. Z> 000000000080:0[ Z]
Read <-e Z> 000000000080:106[ Z]
Read <-x Z> 000000000080:106[ Z]
Read <-0 Z> 000000000080:0[ Z]
Read <0 Z> 000000000000:0[ Z]
Read <-.5 Z> 800000000080:0[ Z]
Read <+ Z> 000000000000:106[ Z]
Read <. Z> 000000000000:0[ Z]
Read <-$ Z> 000000000080:106[ Z]
Read <-0.0 Z> 000000000080:0[ Z]
Read <-e5 Z> 000000000080:0[ Z]
Read <--5 Z> 000000000080:106[ Z]
Read <-.e Z> 000000000080:106[ Z]
Read <-1e-40 Z> 00BB3B31618B:0[ Z]
Read <-1e-39 Z> 00A98A7D39AE:0[ Z]
Read <-> at the end 000000000080:106[]
Read <-> at a line's end 000000000080:106[]
Read <-.> at the end 000000000080:0[]
Val <-> 000000000080 code 2
Val <-.> 000000000080 code 0
Val <-e> 000000000080 code 3
Val <-x> 000000000080 code 2
Val <-0> 000000000080 code 0
Val <0> 000000000000 code 0
Val <-.5> 800000000080 code 0
Val <+> 000000000000 code 2
Val <.> 000000000000 code 0
Val <-$> 000000000080 code 2
Val <-0.0> 000000000080 code 0
Val <-e5> 000000000080 code 0
Val <--5> 000000000080 code 2
Val <-.e> 000000000080 code 4
Val <-1e-40> 00BB3B31618B code 0
Val <-1e-39> 00A98A7D39AE code 0
StrToFloat <-> EConvertError 87000000001A
StrToFloat <-.> EConvertError 87000000001A
StrToFloat <-e> EConvertError 87000000001A
StrToFloat <-x> EConvertError 87000000001A
StrToFloat <-0> 000000000080
StrToFloat <0> 000000000000
StrToFloat <-.5> 800000000080
StrToFloat <+> EConvertError 87000000001A
StrToFloat <.> EConvertError 87000000001A
StrToFloat <-$> EConvertError 87000000001A
StrToFloat <-0.0> 000000000080
StrToFloat <-e5> EConvertError 87000000001A
StrToFloat <--5> EConvertError 87000000001A
StrToFloat <-.e> EConvertError 87000000001A
StrToFloat <-1e-40> 00BB3B31618B
StrToFloat <-1e-39> 00A98A7D39AE
R := D of -0 000000000080
R := E of -0 000000000080
R := -1e-40 00BB3B31618B
R := 1e-39 00A98A7D392E
R := 3e-39 01FF271EAB02
R := 0.5 800000000000
R := R * D - R * D 000000000000
R := -C 000000000000
R := -R * D of 0 000000000080
R := 1e-40 000000000000
R := -1e-40 000000000000
R := 3e-39 01FF271EAB02
R := -0.0 000000000000
R := KN 000000000000
TR 000000000000 TS 000000000000
0 0254EDDCC759 380B38FB9DAA78E4
1 00423C29A07C 37EF940527884ECB
2 0061F52E3D7F 37EFE7A5DEAC253D
3 01E06E180E00 37F001C30DDC0BB1
4 00A656D2736F 358DEE7A4AD4B81F
5 00C817FE702B 01A56E1FC2F8F359
6 000000000000 0000000000000001
7 000000000000 0010000000000000
8 00702477F9DF AB2BFF2EE48E0530
9 00FF271EAB02 37E05563C4FFE223
10 00BB690DB036 3696D601AD376AB9
11 010000000080 B7F0000000000000
12 000000000000 37E0000000000000
13 00872816EA73 37CE7D42C510D952
-0 D=0000000000000000 0
0 with a fraction D=0000000000000000 0
-1 D=BFF0000000000000 -1
*)
