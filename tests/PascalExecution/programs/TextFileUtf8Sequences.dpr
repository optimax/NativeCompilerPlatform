program TextFileUtf8Sequences;
{ A text file in UTF-8 (SetTextCodePage(F, 65001)) read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A UTF-8 Text
  File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as dcc64"): a Char's Read takes a
  character outside the BMP as its two halves, and a sequence cut short, mid-line or by the end of the file, as U+FFFD
  and what Windows makes of the bytes its first says it takes, each read in turn, Eof False and Eoln looking at them
  while any is left; a string's Read, ReadLn, an AnsiChar's Read and a read of a number drop what a Char's Read left; a
  read of a number or an AnsiChar's takes a character as the ANSI code page writes it; a sequence cut short by a #26 ends
  ReadLn and a read of a number and is kept for the next read; with and without a byte order mark, across the buffer's
  end and in a buffer of SetTextBuf's; Eoln True at the line break style's character, CR for CR LF, LF for LF, also in
  Windows' ANSI code page. The output is dcc64's. }

{$APPTYPE CONSOLE}
{$I-}

uses
  System.SysUtils, System.IOUtils;

var
  Root: string;
  F: TextFile;
  Small: array[0..3] of AnsiChar;

function B2S(B: Boolean): string;
begin
  if B then
    Result := 'T'
  else
    Result := 'F';
end;

function State: string;
begin
  Result := B2S(Eof(F)) + B2S(Eoln(F));
end;

function Hex(const S: string): string;
var
  I: Integer;
begin
  Result := IntToStr(Length(S)) + '[';
  for I := 1 to Length(S) do
  begin
    if I > 1 then
      Result := Result + ' ';
    Result := Result + IntToHex(Ord(S[I]), 4);
  end;
  Result := Result + ']';
end;

function Step(Kind: Char): string;
var
  C: Char;
  A: AnsiChar;
  N: Integer;
  D: Double;
  S: string;
begin
  case Kind of
    'C':
      begin
        Read(F, C);
        Result := 'C' + IntToHex(Ord(C), 4);
      end;
    'A':
      begin
        Read(F, A);
        Result := 'A' + IntToHex(Ord(A), 2);
      end;
    'N':
      begin
        N := -1;
        Read(F, N);
        Result := 'N' + IntToStr(N) + ':' + IntToStr(IOResult);
      end;
    'D':
      begin
        D := -1;
        Read(F, D);
        Result := 'D' + FloatToStr(D) + ':' + IntToStr(IOResult);
      end;
    'S':
      begin
        Read(F, S);
        Result := 'S' + Hex(S);
      end;
    'L':
      begin
        ReadLn(F, S);
        Result := 'L' + Hex(S);
      end;
    'K':
      begin
        ReadLn(F, C);
        Result := 'K' + IntToHex(Ord(C), 4);
      end;
    'R':
      begin
        ReadLn(F);
        Result := 'R';
      end;
  else
    Result := '?';
  end;
  Result := Result + '/' + State;
end;

procedure RunWith(const Name, Steps: string; const B: array of Byte; Page, Skip, BufSize: Integer; LF: Boolean);
var
  Bytes: TBytes;
  I: Integer;
  C: Char;
  S: string;
begin
  SetLength(Bytes, Length(B));
  for I := 0 to High(B) do
    Bytes[I] := B[I];
  TFile.WriteAllBytes(TPath.Combine(Root, 't.txt'), Bytes);
  AssignFile(F, TPath.Combine(Root, 't.txt'));
  if BufSize > 0 then
    SetTextBuf(F, Small, BufSize);
  if LF then
    SetLineBreakStyle(F, tlbsLF);
  if Page <> 0 then
    SetTextCodePage(F, Page);
  Reset(F);
  for I := 1 to Skip do
    Read(F, C);
  S := Name + ' ' + Steps + ': ' + State;
  for I := 1 to Length(Steps) do
    S := S + ' ' + Step(Steps[I]);
  CloseFile(F);
  WriteLn(S, ' io ', IOResult);
end;

procedure Run(const Name, Steps: string; const B: array of Byte);
begin
  RunWith(Name, Steps, B, 65001, 0, 0, False);
end;

{ The bytes of Count a's and then those of B. }
function After(Count: Integer; const B: array of Byte): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Count + Length(B));
  for I := 0 to Count - 1 do
    Result[I] := Ord('a');
  for I := 0 to High(B) do
    Result[Count + I] := B[I];
end;

procedure Sequences(const Name: string; const B: array of Byte);
begin
  Run(Name, 'CCCCCCC', B);
  Run(Name, 'AAAAAAA', B);
  Run(Name, 'SSS', B);
  Run(Name, 'LLL', B);
  Run(Name, 'KKK', B);
end;

begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-utf8text-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Root);
  try
    { Characters outside the BMP. }
    Sequences('a F0 9F 98 80 b', [$61, $F0, $9F, $98, $80, $62]);
    Sequences('F0 9F 98 80', [$F0, $9F, $98, $80]);
    Sequences('F0 9F 98 80 CR LF c', [$F0, $9F, $98, $80, 13, 10, $63]);
    Sequences('F0 9F 98 80 F0 9F 98 81', [$F0, $9F, $98, $80, $F0, $9F, $98, $81]);
    Sequences('F0 9F 98 80 1A b', [$F0, $9F, $98, $80, $1A, $62]);
    { Sequences cut short by the end of the file. }
    Sequences('a C3', [$61, $C3]);
    Sequences('a E2 82', [$61, $E2, $82]);
    Sequences('a F0 9F 98', [$61, $F0, $9F, $98]);
    Sequences('a F0', [$61, $F0]);
    Sequences('F0 9F 98 80 E9', [$F0, $9F, $98, $80, $E9]);
    { Sequences cut short mid-line, by a #26, and bytes that are not UTF-8. }
    Sequences('a C3 b', [$61, $C3, $62]);
    Sequences('a E2 82 b', [$61, $E2, $82, $62]);
    Sequences('a F0 9F 98 b', [$61, $F0, $9F, $98, $62]);
    Sequences('a C3 CR LF b', [$61, $C3, 13, 10, $62]);
    Sequences('a F0 9F 98 CR LF b', [$61, $F0, $9F, $98, 13, 10, $62]);
    Sequences('a E2 82 LF b', [$61, $E2, $82, 10, $62]);
    Sequences('C3 1A b', [$C3, $1A, $62]);
    Sequences('F0 41 1A y z', [$F0, $41, $1A, $79, $7A]);
    Run('E2 0D 41 x', 'CCCCCC', [$E2, $0D, $41, $78]);
    Run('E2 0D 41 x', 'AAAA', [$E2, $0D, $41, $78]);
    Run('E2 0D 41 x', 'KKK', [$E2, $0D, $41, $78]);
    Sequences('ED A0 80 b', [$ED, $A0, $80, $62]);
    Sequences('ED A0 BD ED B8 80 b', [$ED, $A0, $BD, $ED, $B8, $80, $62]);
    Sequences('80 b', [$80, $62]);
    Sequences('C0 AF b', [$C0, $AF, $62]);
    Sequences('F4 90 80 80 b', [$F4, $90, $80, $80, $62]);
    Sequences('F8 88 80 80 80 b', [$F8, $88, $80, $80, $80, $62]);
    Sequences('C3 A9 E2 82 AC C4 B1', [$C3, $A9, $E2, $82, $AC, $C4, $B1]);
    Sequences('a 1A b c', [$61, $1A, $62, $63]);
    Sequences('empty', []);
    { With a byte order mark, which is read as U+FEFF. }
    Sequences('BOM a F0 9F 98 80', [$EF, $BB, $BF, $61, $F0, $9F, $98, $80]);
    Sequences('BOM', [$EF, $BB, $BF]);
    Sequences('BOM x CR LF y', [$EF, $BB, $BF, $78, 13, 10, $79]);
    { The bytes a sequence's first says it takes, whatever they are. }
    Run('x C0 LF y z', 'CRCC', [$78, $C0, 10, $79, $7A]);
    Run('x C2 LF y z', 'CRCC', [$78, $C2, 10, $79, $7A]);
    Run('x E0 LF y z w', 'CRCC', [$78, $E0, 10, $79, $7A, $77]);
    Run('x F4 LF y z w v', 'CRCC', [$78, $F4, 10, $79, $7A, $77, $76]);
    Run('x F5 LF y z w v', 'CRCC', [$78, $F5, 10, $79, $7A, $77, $76]);
    Run('a E2 82 LF b CR LF c', 'CRC', [$61, $E2, $82, 10, $62, 13, 10, $63]);
    Run('a C4 8A b LF c', 'CRC', [$61, $C4, $8A, $62, 10, $63]);
    { ReadLn ended by a sequence cut short, which the next read takes. }
    Run('a C3', 'CRCC', [$61, $C3]);
    Run('C3', 'RCC', [$C3]);
    Run('a b C3', 'CRCC', [$61, $62, $C3]);
    Run('a b C3 b', 'CRCC', [$61, $62, $C3, $62]);
    Run('a C3 1A b', 'CRCCC', [$61, $C3, $1A, $62]);
    Run('x F0 1A y z', 'CRCCCCC', [$78, $F0, $1A, $79, $7A]);
    Run('x F0 9F LF', 'CRCCC', [$78, $F0, $9F, 10]);
    Run('a C3 1A b c', 'CRSC', [$61, $C3, $1A, $62, $63]);
    Run('a C3 1A b c', 'CRNC', [$61, $C3, $1A, $62, $63]);
    Run('a C3 1A b c', 'CRAAA', [$61, $C3, $1A, $62, $63]);
    Run('a C3 1A b c', 'CRRC', [$61, $C3, $1A, $62, $63]);
    { What a Char's Read leaves, which the other reads drop. }
    Run('F0 9F 98 80 7 CR LF 8', 'CS', [$F0, $9F, $98, $80, $37, 13, 10, $38]);
    Run('F0 9F 98 80 7 CR LF 8', 'CRC', [$F0, $9F, $98, $80, $37, 13, 10, $38]);
    Run('F0 9F 98 80 7 CR LF 8', 'CNC', [$F0, $9F, $98, $80, $37, 13, 10, $38]);
    Run('F0 9F 98 80 CR LF 8', 'CSRC', [$F0, $9F, $98, $80, 13, 10, $38]);
    Run('F0 9F 98 80 x y CR LF z', 'CCSRC', [$F0, $9F, $98, $80, $78, $79, 13, 10, $7A]);
    Run('C3 7 sp 8', 'CNC', [$C3, $37, $20, $38]);
    Run('E2 7 8 sp 9', 'CCNC', [$E2, $37, $38, $20, $39]);
    Run('C3 b c', 'CSC', [$C3, $62, $63]);
    Run('C3 b c', 'CAC', [$C3, $62, $63]);
    Run('F0 9F 98 80 c', 'CAC', [$F0, $9F, $98, $80, $63]);
    Run('C3 1A b c', 'CSC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'CNC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'CRC', [$C3, $1A, $62, $63]);
    { An AnsiChar's Read: the ANSI code page's character, a pair's two halves, the end first for a sequence cut short. }
    Run('C4 B1 x', 'AAA', [$C4, $B1, $78]);
    Run('EF BC 91 E2 80 82 C2 B9', 'AAAA', [$EF, $BC, $91, $E2, $80, $82, $C2, $B9]);
    Run('E2 C4 8D x', 'AAA', [$E2, $C4, $8D, $78]);
    Run('F0 9F 98 80 7', 'AAC', [$F0, $9F, $98, $80, $37]);
    Run('F0 9F 98 80 7', 'ANC', [$F0, $9F, $98, $80, $37]);
    Run('F0 9F 98 80 7', 'ASC', [$F0, $9F, $98, $80, $37]);
    Run('F0 9F 98 80 7', 'ACC', [$F0, $9F, $98, $80, $37]);
    Run('C3 1A b c', 'AAAA', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'ASC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'ANC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'ARC', [$C3, $1A, $62, $63]);
    { Reads of numbers. }
    Run('12 F0 9F 98 80 34', 'NNN', [$31, $32, $20, $F0, $9F, $98, $80, $20, $33, $34]);
    Run('12 C3', 'NNNC', [$31, $32, $20, $C3]);
    Run('C3', 'NNNC', [$C3]);
    Run('sp sp C3', 'NNNC', [$20, $20, $C3]);
    Run('12C3', 'NNNC', [$31, $32, $C3]);
    Run('12 C3 sp', 'NNC', [$31, $32, $20, $C3, $20]);
    Run('C3 5', 'NNC', [$C3, $20, $35]);
    Run('12 C3 CR LF 5', 'NNNC', [$31, $32, $20, $C3, 13, 10, $35]);
    Run('12 C3 LF 5', 'NNC', [$31, $32, $20, $C3, 10, $35]);
    Run('12 E2 82', 'NNNC', [$31, $32, $20, $E2, $82]);
    Run('12 E2 82 5', 'NNC', [$31, $32, $20, $E2, $82, $35]);
    Run('12 E2 82 sp 5', 'NNC', [$31, $32, $20, $E2, $82, $20, $35]);
    Run('5 E2 LF 82 6', 'NNNC', [$35, $20, $E2, 10, $82, $20, $36]);
    Run('12 C3 1A 5', 'NNNCC', [$31, $32, $20, $C3, $1A, $35]);
    Run('1 sp F0 9F', 'NNNNC', [$31, $20, $F0, $9F]);
    Run('C2 A0 7', 'NNC', [$C2, $A0, $37]);
    Run('80 7', 'NNC', [$80, $20, $37]);
    Run('C4 8A 5', 'NNC', [$C4, $8A, $35]);
    Run('EF BC 91 EF BC 92', 'NNC', [$EF, $BC, $91, $EF, $BC, $92]);
    Run('1 E2 80 82 2', 'NNC', [$31, $E2, $80, $82, $32]);
    Run('BOM 12', 'NNC', [$EF, $BB, $BF, $31, $32]);
    Run('1.5 C3', 'DDDC', [$31, $2E, $35, $C3]);
    Run('2 sp C3', 'DDDC', [$32, $20, $C3]);
    Run('1 EF BC 8E 5', 'DDC', [$31, $EF, $BC, $8E, $35]);
    Run('C3', 'NSC', [$C3]);
    Run('C3 1A b c', 'NSC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'NLC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'NCSC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'NCCC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'NAAA', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'NNC', [$C3, $1A, $62, $63]);
    Run('C3 1A b c', 'NNNC', [$C3, $1A, $62, $63]);
    Run('C3 1A b LF c', 'NRCC', [$C3, $1A, $62, 10, $63]);
    { Across the buffer's end, and in a buffer of 4 bytes. }
    RunWith('127 a F0 9F 98 80 b', 'CCCC', After(127, [$F0, $9F, $98, $80, $62]), 65001, 127, 0, False);
    RunWith('126 a F0 9F 98 80 b', 'CCCC', After(126, [$F0, $9F, $98, $80, $62]), 65001, 126, 0, False);
    RunWith('127 a C3', 'CCC', After(127, [$C3]), 65001, 127, 0, False);
    RunWith('127 a C3', 'RCC', After(127, [$C3]), 65001, 126, 0, False);
    RunWith('126 a 32 E2 82 sp 5', 'NNC', After(126, [$20, $E2, $82, $20, $35]), 65001, 126, 0, False);
    RunWith('small: a b c F0 9F 98 80 d', 'CCCCCC', [$61, $62, $63, $F0, $9F, $98, $80, $64], 65001, 0, 4, False);
    RunWith('small: a b c C3', 'CCCCC', [$61, $62, $63, $C3], 65001, 0, 4, False);
    RunWith('small: a b c C3', 'CCRCC', [$61, $62, $63, $C3], 65001, 0, 4, False);
    RunWith('small: 1 2 3 sp E2 82', 'NNNC', [$31, $32, $33, $20, $E2, $82], 65001, 0, 4, False);
    { Eoln at the line break style's character. }
    RunWith('a LF b', 'CCC', [$61, 10, $62], 65001, 0, 0, False);
    RunWith('a LF b', 'CCC', [$61, 10, $62], 65001, 0, 0, True);
    RunWith('a CR LF b', 'CCCC', [$61, 13, 10, $62], 65001, 0, 0, False);
    RunWith('a CR LF b', 'CCCC', [$61, 13, 10, $62], 65001, 0, 0, True);
    RunWith('a LF b', 'SSLL', [$61, 10, $62], 65001, 0, 0, False);
    RunWith('a LF b', 'SSLL', [$61, 10, $62], 65001, 0, 0, True);
    RunWith('LF LF b', 'CCC', [10, 10, $62], 65001, 0, 0, False);
    RunWith('LF LF b', 'CCC', [10, 10, $62], 65001, 0, 0, True);
    RunWith('a LF b', 'CCC', [$61, 10, $62], 0, 0, 0, False);
    RunWith('a LF b', 'CCC', [$61, 10, $62], 0, 0, 0, True);
    RunWith('a CR LF b', 'CCCC', [$61, 13, 10, $62], 0, 0, 0, False);
    RunWith('a CR LF b', 'CCCC', [$61, 13, 10, $62], 0, 0, 0, True);
    RunWith('a LF CR LF b', 'SRSRS', [$61, 10, 13, 10, $62], 0, 0, 0, False);
    RunWith('a LF CR LF b', 'SRSRS', [$61, 10, 13, 10, $62], 0, 0, 0, True);
    RunWith('12 LF 5', 'NNN', [$31, $32, 10, $35], 0, 0, 0, False);
    RunWith('12 LF 5', 'NNN', [$31, $32, 10, $35], 0, 0, 0, True);
  finally
    TDirectory.Delete(Root, True);
  end;
end.

(* Output:
a F0 9F 98 80 b CCCCCCC: FF C0061/FF CD83D/FF CDE00/FF C0062/TT C001A/TT C001A/TT C001A/TT io 0
a F0 9F 98 80 b AAAAAAA: FF A61/FF A3F/FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT io 0
a F0 9F 98 80 b SSS: FF S4[0061 D83D DE00 0062]/TT S0[]/TT S0[]/TT io 0
a F0 9F 98 80 b LLL: FF L4[0061 D83D DE00 0062]/TT L0[]/TT L0[]/TT io 0
a F0 9F 98 80 b KKK: FF K0061/TT K001A/TT K001A/TT io 0
F0 9F 98 80 CCCCCCC: FF CD83D/FF CDE00/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
F0 9F 98 80 AAAAAAA: FF A3F/FF A3F/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
F0 9F 98 80 SSS: FF S2[D83D DE00]/TT S0[]/TT S0[]/TT io 0
F0 9F 98 80 LLL: FF L2[D83D DE00]/TT L0[]/TT L0[]/TT io 0
F0 9F 98 80 KKK: FF KD83D/TT K001A/TT K001A/TT io 0
F0 9F 98 80 CR LF c CCCCCCC: FF CD83D/FF CDE00/FT C000D/FF C000A/FF C0063/TT C001A/TT C001A/TT io 0
F0 9F 98 80 CR LF c AAAAAAA: FF A3F/FF A3F/FT A0D/FF A0A/FF A63/TT A1A/TT A1A/TT io 0
F0 9F 98 80 CR LF c SSS: FF S2[D83D DE00]/FT S0[]/FT S0[]/FT io 0
F0 9F 98 80 CR LF c LLL: FF L2[D83D DE00]/FF L1[0063]/TT L0[]/TT io 0
F0 9F 98 80 CR LF c KKK: FF KD83D/FF K0063/TT K001A/TT io 0
F0 9F 98 80 F0 9F 98 81 CCCCCCC: FF CD83D/FF CDE00/FF CD83D/FF CDE01/TT C001A/TT C001A/TT C001A/TT io 0
F0 9F 98 80 F0 9F 98 81 AAAAAAA: FF A3F/FF A3F/FF A3F/FF A3F/TT A1A/TT A1A/TT A1A/TT io 0
F0 9F 98 80 F0 9F 98 81 SSS: FF S4[D83D DE00 D83D DE01]/TT S0[]/TT S0[]/TT io 0
F0 9F 98 80 F0 9F 98 81 LLL: FF L4[D83D DE00 D83D DE01]/TT L0[]/TT L0[]/TT io 0
F0 9F 98 80 F0 9F 98 81 KKK: FF KD83D/TT K001A/TT K001A/TT io 0
F0 9F 98 80 1A b CCCCCCC: FF CD83D/FF CDE00/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
F0 9F 98 80 1A b AAAAAAA: FF A3F/FF A3F/TT A1A/FF A62/TT A1A/TT A1A/TT A1A/TT io 0
F0 9F 98 80 1A b SSS: FF S2[D83D DE00]/TT S0[]/TT S0[]/TT io 0
F0 9F 98 80 1A b LLL: FF L2[D83D DE00]/FF L1[0062]/TT L0[]/TT io 0
F0 9F 98 80 1A b KKK: FF KD83D/FF K0062/TT K001A/TT io 0
a C3 CCCCCCC: FF C0061/FF CFFFD/FT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a C3 AAAAAAA: FF A61/FF A1A/FF A3F/FT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a C3 SSS: FF S2[0061 FFFD]/TT S0[]/TT S0[]/TT io 0
a C3 LLL: FF L2[0061 FFFD]/TT L0[]/TT L0[]/TT io 0
a C3 KKK: FF K0061/FF KFFFD/TT K001A/TT io 0
a E2 82 CCCCCCC: FF C0061/FF CFFFD/FT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a E2 82 AAAAAAA: FF A61/FF A1A/FF A3F/FT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a E2 82 SSS: FF S2[0061 FFFD]/TT S0[]/TT S0[]/TT io 0
a E2 82 LLL: FF L2[0061 FFFD]/TT L0[]/TT L0[]/TT io 0
a E2 82 KKK: FF K0061/FF KFFFD/TT K001A/TT io 0
a F0 9F 98 CCCCCCC: FF C0061/FF CFFFD/FT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a F0 9F 98 AAAAAAA: FF A61/FF A1A/FF A3F/FT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a F0 9F 98 SSS: FF S2[0061 FFFD]/TT S0[]/TT S0[]/TT io 0
a F0 9F 98 LLL: FF L2[0061 FFFD]/TT L0[]/TT L0[]/TT io 0
a F0 9F 98 KKK: FF K0061/FF KFFFD/TT K001A/TT io 0
a F0 CCCCCCC: FF C0061/FF CFFFD/FT C001A/FT C001A/FT C001A/TT C001A/TT C001A/TT io 0
a F0 AAAAAAA: FF A61/FF A1A/FF A3F/FT A1A/FT A1A/FT A1A/TT A1A/TT io 0
a F0 SSS: FF S2[0061 FFFD]/TT S0[]/TT S0[]/TT io 0
a F0 LLL: FF L2[0061 FFFD]/TT L0[]/TT L0[]/TT io 0
a F0 KKK: FF K0061/FF KFFFD/TT K001A/TT io 0
F0 9F 98 80 E9 CCCCCCC: FF CD83D/FF CDE00/FF CFFFD/FT C001A/FT C001A/TT C001A/TT C001A/TT io 0
F0 9F 98 80 E9 AAAAAAA: FF A3F/FF A3F/FF A1A/FF A3F/FT A1A/FT A1A/TT A1A/TT io 0
F0 9F 98 80 E9 SSS: FF S3[D83D DE00 FFFD]/TT S0[]/TT S0[]/TT io 0
F0 9F 98 80 E9 LLL: FF L3[D83D DE00 FFFD]/TT L0[]/TT L0[]/TT io 0
F0 9F 98 80 E9 KKK: FF KD83D/FF KFFFD/TT K001A/TT io 0
a C3 b CCCCCCC: FF C0061/FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a C3 b AAAAAAA: FF A61/FF A3F/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a C3 b SSS: FF S3[0061 FFFD 0062]/TT S0[]/TT S0[]/TT io 0
a C3 b LLL: FF L3[0061 FFFD 0062]/TT L0[]/TT L0[]/TT io 0
a C3 b KKK: FF K0061/TT K001A/TT K001A/TT io 0
a E2 82 b CCCCCCC: FF C0061/FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a E2 82 b AAAAAAA: FF A61/FF A3F/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a E2 82 b SSS: FF S3[0061 FFFD 0062]/TT S0[]/TT S0[]/TT io 0
a E2 82 b LLL: FF L3[0061 FFFD 0062]/TT L0[]/TT L0[]/TT io 0
a E2 82 b KKK: FF K0061/TT K001A/TT K001A/TT io 0
a F0 9F 98 b CCCCCCC: FF C0061/FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a F0 9F 98 b AAAAAAA: FF A61/FF A3F/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a F0 9F 98 b SSS: FF S3[0061 FFFD 0062]/TT S0[]/TT S0[]/TT io 0
a F0 9F 98 b LLL: FF L3[0061 FFFD 0062]/TT L0[]/TT L0[]/TT io 0
a F0 9F 98 b KKK: FF K0061/TT K001A/TT K001A/TT io 0
a C3 CR LF b CCCCCCC: FF C0061/FF CFFFD/FT C000D/FF C000A/FF C0062/TT C001A/TT C001A/TT io 0
a C3 CR LF b AAAAAAA: FF A61/FF A3F/FF A0A/FF A62/TT A1A/TT A1A/TT A1A/TT io 0
a C3 CR LF b SSS: FF S2[0061 FFFD]/FT S0[]/FT S0[]/FT io 0
a C3 CR LF b LLL: FF L2[0061 FFFD]/FF L1[0062]/TT L0[]/TT io 0
a C3 CR LF b KKK: FF K0061/FF K0062/TT K001A/TT io 0
a F0 9F 98 CR LF b CCCCCCC: FF C0061/FF CFFFD/FT C000D/FF C000A/FF C0062/TT C001A/TT C001A/TT io 0
a F0 9F 98 CR LF b AAAAAAA: FF A61/FF A3F/FF A0A/FF A62/TT A1A/TT A1A/TT A1A/TT io 0
a F0 9F 98 CR LF b SSS: FF S2[0061 FFFD]/FT S0[]/FT S0[]/FT io 0
a F0 9F 98 CR LF b LLL: FF L2[0061 FFFD]/FF L1[0062]/TT L0[]/TT io 0
a F0 9F 98 CR LF b KKK: FF K0061/FF K0062/TT K001A/TT io 0
a E2 82 LF b CCCCCCC: FF C0061/FF CFFFD/FF C000A/FF C0062/TT C001A/TT C001A/TT C001A/TT io 0
a E2 82 LF b AAAAAAA: FF A61/FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
a E2 82 LF b SSS: FF S2[0061 FFFD]/FF S0[]/FF S0[]/FF io 0
a E2 82 LF b LLL: FF L2[0061 FFFD]/FF L1[0062]/TT L0[]/TT io 0
a E2 82 LF b KKK: FF K0061/TT K001A/TT K001A/TT io 0
C3 1A b CCCCCCC: FF CFFFD/FT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
C3 1A b AAAAAAA: FF A1A/FF A3F/FT A1A/FF A62/TT A1A/TT A1A/TT A1A/TT io 0
C3 1A b SSS: FF S1[FFFD]/TT S0[]/TT S0[]/TT io 0
C3 1A b LLL: FF L1[FFFD]/FF L1[0062]/TT L0[]/TT io 0
C3 1A b KKK: FF KFFFD/FF K0062/TT K001A/TT io 0
F0 41 1A y z CCCCCCC: FF CFFFD/FF C0041/FT C001A/FT C001A/TT C001A/FF C007A/TT C001A/TT io 0
F0 41 1A y z AAAAAAA: FF A1A/FF A3F/FF A41/FT A1A/FT A1A/FF A79/FF A7A/TT io 0
F0 41 1A y z SSS: FF S2[FFFD 0041]/TT S0[]/TT S0[]/TT io 0
F0 41 1A y z LLL: FF L2[FFFD 0041]/FF L2[0079 007A]/TT L0[]/TT io 0
F0 41 1A y z KKK: FF KFFFD/FF K0079/TT K001A/TT io 0
E2 0D 41 x CCCCCC: FF CFFFD/FT C000D/FF C0041/FF C0078/TT C001A/TT C001A/TT io 0
E2 0D 41 x AAAA: FF A3F/FF A78/TT A1A/TT A1A/TT io 0
E2 0D 41 x KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
ED A0 80 b CCCCCCC: FF CFFFD/FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
ED A0 80 b AAAAAAA: FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
ED A0 80 b SSS: FF S3[FFFD FFFD 0062]/TT S0[]/TT S0[]/TT io 0
ED A0 80 b LLL: FF L3[FFFD FFFD 0062]/TT L0[]/TT L0[]/TT io 0
ED A0 80 b KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
ED A0 BD ED B8 80 b CCCCCCC: FF CFFFD/FF CFFFD/FF CFFFD/FF CFFFD/FF C0062/TT C001A/TT C001A/TT io 0
ED A0 BD ED B8 80 b AAAAAAA: FF A3F/FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
ED A0 BD ED B8 80 b SSS: FF S5[FFFD FFFD FFFD FFFD 0062]/TT S0[]/TT S0[]/TT io 0
ED A0 BD ED B8 80 b LLL: FF L5[FFFD FFFD FFFD FFFD 0062]/TT L0[]/TT L0[]/TT io 0
ED A0 BD ED B8 80 b KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
80 b CCCCCCC: FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
80 b AAAAAAA: FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
80 b SSS: FF S2[FFFD 0062]/TT S0[]/TT S0[]/TT io 0
80 b LLL: FF L2[FFFD 0062]/TT L0[]/TT L0[]/TT io 0
80 b KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
C0 AF b CCCCCCC: FF CFFFD/FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
C0 AF b AAAAAAA: FF A3F/FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
C0 AF b SSS: FF S3[FFFD FFFD 0062]/TT S0[]/TT S0[]/TT io 0
C0 AF b LLL: FF L3[FFFD FFFD 0062]/TT L0[]/TT L0[]/TT io 0
C0 AF b KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
F4 90 80 80 b CCCCCCC: FF CFFFD/FF CFFFD/FF CFFFD/FF C0062/TT C001A/TT C001A/TT C001A/TT io 0
F4 90 80 80 b AAAAAAA: FF A3F/FF A62/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
F4 90 80 80 b SSS: FF S4[FFFD FFFD FFFD 0062]/TT S0[]/TT S0[]/TT io 0
F4 90 80 80 b LLL: FF L4[FFFD FFFD FFFD 0062]/TT L0[]/TT L0[]/TT io 0
F4 90 80 80 b KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
F8 88 80 80 80 b CCCCCCC: FF CFFFD/FF CFFFD/FF CFFFD/FF CFFFD/FF CFFFD/FF C0062/TT C001A/TT io 0
F8 88 80 80 80 b AAAAAAA: FF A3F/FF A3F/FF A3F/FF A3F/FF A3F/FF A62/TT A1A/TT io 0
F8 88 80 80 80 b SSS: FF S6[FFFD FFFD FFFD FFFD FFFD 0062]/TT S0[]/TT S0[]/TT io 0
F8 88 80 80 80 b LLL: FF L6[FFFD FFFD FFFD FFFD FFFD 0062]/TT L0[]/TT L0[]/TT io 0
F8 88 80 80 80 b KKK: FF KFFFD/TT K001A/TT K001A/TT io 0
C3 A9 E2 82 AC C4 B1 CCCCCCC: FF C00E9/FF C20AC/FF C0131/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
C3 A9 E2 82 AC C4 B1 AAAAAAA: FF AE9/FF A80/FF A69/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
C3 A9 E2 82 AC C4 B1 SSS: FF S3[00E9 20AC 0131]/TT S0[]/TT S0[]/TT io 0
C3 A9 E2 82 AC C4 B1 LLL: FF L3[00E9 20AC 0131]/TT L0[]/TT L0[]/TT io 0
C3 A9 E2 82 AC C4 B1 KKK: FF K00E9/TT K001A/TT K001A/TT io 0
a 1A b c CCCCCCC: FF C0061/TT C001A/FF C0063/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
a 1A b c AAAAAAA: FF A61/TT A1A/FF A62/FF A63/TT A1A/TT A1A/TT A1A/TT io 0
a 1A b c SSS: FF S1[0061]/TT S0[]/TT S0[]/TT io 0
a 1A b c LLL: FF L1[0061]/FF L2[0062 0063]/TT L0[]/TT io 0
a 1A b c KKK: FF K0061/FF K0062/TT K001A/TT io 0
empty CCCCCCC: TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
empty AAAAAAA: TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
empty SSS: TT S0[]/TT S0[]/TT S0[]/TT io 0
empty LLL: TT L0[]/TT L0[]/TT L0[]/TT io 0
empty KKK: TT K001A/TT K001A/TT K001A/TT io 0
BOM a F0 9F 98 80 CCCCCCC: FF CFEFF/FF C0061/FF CD83D/FF CDE00/TT C001A/TT C001A/TT C001A/TT io 0
BOM a F0 9F 98 80 AAAAAAA: FF A3F/FF A61/FF A3F/FF A3F/TT A1A/TT A1A/TT A1A/TT io 0
BOM a F0 9F 98 80 SSS: FF S4[FEFF 0061 D83D DE00]/TT S0[]/TT S0[]/TT io 0
BOM a F0 9F 98 80 LLL: FF L4[FEFF 0061 D83D DE00]/TT L0[]/TT L0[]/TT io 0
BOM a F0 9F 98 80 KKK: FF KFEFF/TT K001A/TT K001A/TT io 0
BOM CCCCCCC: FF CFEFF/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT C001A/TT io 0
BOM AAAAAAA: FF A3F/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT A1A/TT io 0
BOM SSS: FF S1[FEFF]/TT S0[]/TT S0[]/TT io 0
BOM LLL: FF L1[FEFF]/TT L0[]/TT L0[]/TT io 0
BOM KKK: FF KFEFF/TT K001A/TT K001A/TT io 0
BOM x CR LF y CCCCCCC: FF CFEFF/FF C0078/FT C000D/FF C000A/FF C0079/TT C001A/TT C001A/TT io 0
BOM x CR LF y AAAAAAA: FF A3F/FF A78/FT A0D/FF A0A/FF A79/TT A1A/TT A1A/TT io 0
BOM x CR LF y SSS: FF S2[FEFF 0078]/FT S0[]/FT S0[]/FT io 0
BOM x CR LF y LLL: FF L2[FEFF 0078]/FF L1[0079]/TT L0[]/TT io 0
BOM x CR LF y KKK: FF KFEFF/FF K0079/TT K001A/TT io 0
x C0 LF y z CRCC: FF C0078/FF R/FF C0079/FF C007A/TT io 0
x C2 LF y z CRCC: FF C0078/FF R/TT C001A/TT C001A/TT io 0
x E0 LF y z w CRCC: FF C0078/FF R/TT C001A/TT C001A/TT io 0
x F4 LF y z w v CRCC: FF C0078/FF R/TT C001A/TT C001A/TT io 0
x F5 LF y z w v CRCC: FF C0078/FF R/FF C0079/FF C007A/FF io 0
a E2 82 LF b CR LF c CRC: FF C0061/FF R/FF C0063/TT io 0
a C4 8A b LF c CRC: FF C0061/FF R/FF C0063/TT io 0
a C3 CRCC: FF C0061/FF R/FF CFFFD/FT C001A/TT io 0
C3 RCC: FF R/FF CFFFD/FT C001A/TT io 0
a b C3 CRCC: FF C0061/FF R/FF CFFFD/FT C001A/TT io 0
a b C3 b CRCC: FF C0061/FF R/TT C001A/TT C001A/TT io 0
a C3 1A b CRCCC: FF C0061/FF R/FF CFFFD/FT C001A/FF C0062/TT io 0
x F0 1A y z CRCCCCC: FF C0078/FF R/FF CFFFD/FT C001A/FT C001A/FT C001A/FF C0079/FF io 0
x F0 9F LF CRCCC: FF C0078/FF R/FF CFFFD/FF C000A/FT C001A/TT io 0
a C3 1A b c CRSC: FF C0061/FF R/FF S4[FFFD 001A 0062 0063]/TT C001A/TT io 0
a C3 1A b c CRNC: FF C0061/FF R/FF N0:106/FT C0062/FF io 0
a C3 1A b c CRAAA: FF C0061/FF R/FF A3F/FT A1A/FF A62/FF io 0
a C3 1A b c CRRC: FF C0061/FF R/FF R/TT C001A/TT io 0
F0 9F 98 80 7 CR LF 8 CS: FF CD83D/FF S1[0037]/FT io 0
F0 9F 98 80 7 CR LF 8 CRC: FF CD83D/FF R/FF C0038/TT io 0
F0 9F 98 80 7 CR LF 8 CNC: FF CD83D/FF N7:0/FT C000D/FF io 0
F0 9F 98 80 CR LF 8 CSRC: FF CD83D/FF S0[]/FT R/FF C0038/TT io 0
F0 9F 98 80 x y CR LF z CCSRC: FF CD83D/FF CDE00/FF S2[0078 0079]/FT R/FF C007A/TT io 0
C3 7 sp 8 CNC: FF CFFFD/FF N8:0/TT C001A/TT io 0
E2 7 8 sp 9 CCNC: FF CFFFD/FF C0037/FF N9:0/TT C001A/TT io 0
C3 b c CSC: FF CFFFD/FF S1[0063]/TT C001A/TT io 0
C3 b c CAC: FF CFFFD/FF A63/TT C001A/TT io 0
F0 9F 98 80 c CAC: FF CD83D/FF A63/TT C001A/TT io 0
C3 1A b c CSC: FF CFFFD/FT S0[]/TT C001A/FF io 0
C3 1A b c CNC: FF CFFFD/FT N0:0/TT C001A/FF io 0
C3 1A b c CRC: FF CFFFD/FT R/FF C0062/FF io 0
C4 B1 x AAA: FF A69/FF A78/TT A1A/TT io 0
EF BC 91 E2 80 82 C2 B9 AAAA: FF A31/FF A20/FF AB9/TT A1A/TT io 0
E2 C4 8D x AAA: FF A3F/FF A78/TT A1A/TT io 0
F0 9F 98 80 7 AAC: FF A3F/FF A3F/FF C0037/TT io 0
F0 9F 98 80 7 ANC: FF A3F/FF N0:106/TT C001A/TT io 0
F0 9F 98 80 7 ASC: FF A3F/FF S2[003F 0037]/TT C001A/TT io 0
F0 9F 98 80 7 ACC: FF A3F/FF C0037/TT C001A/TT io 0
C3 1A b c AAAA: FF A1A/FF A3F/FT A1A/FF A62/FF io 0
C3 1A b c ASC: FF A1A/FF S4[FFFD 001A 0062 0063]/TT C001A/TT io 0
C3 1A b c ANC: FF A1A/FF N0:106/FT C0062/FF io 0
C3 1A b c ARC: FF A1A/FF R/TT C001A/TT io 0
12 F0 9F 98 80 34 NNN: FF N12:0/FF N0:106/FF N34:0/TT io 0
12 C3 NNNC: FF N12:0/FF N0:0/FF N0:106/FT C001A/TT io 0
C3 NNNC: FF N0:0/FF N0:106/FT N0:0/TT C001A/TT io 0
sp sp C3 NNNC: FF N0:0/FF N0:106/FT N0:0/TT C001A/TT io 0
12C3 NNNC: FF N12:0/FF N0:106/FT N0:0/TT C001A/TT io 0
12 C3 sp NNC: FF N12:0/FF N0:106/TT C001A/TT io 0
C3 5 NNC: FF N0:106/TT N0:0/TT C001A/TT io 0
12 C3 CR LF 5 NNNC: FF N12:0/FF N0:106/FF N5:0/TT C001A/TT io 0
12 C3 LF 5 NNC: FF N12:0/FF N0:106/TT C001A/TT io 0
12 E2 82 NNNC: FF N12:0/FF N0:0/FF N0:106/FT C001A/TT io 0
12 E2 82 5 NNC: FF N12:0/FF N0:106/TT C001A/TT io 0
12 E2 82 sp 5 NNC: FF N12:0/FF N0:106/TT C001A/TT io 0
5 E2 LF 82 6 NNNC: FF N5:0/FF N0:106/FF N6:0/TT C001A/TT io 0
12 C3 1A 5 NNNCC: FF N12:0/FF N0:0/FF N0:106/FT C001A/TT C001A/TT io 0
1 sp F0 9F NNNNC: FF N1:0/FF N0:0/FF N0:106/FT N0:0/TT C001A/TT io 0
C2 A0 7 NNC: FF N0:106/TT N0:0/TT C001A/TT io 0
80 7 NNC: FF N0:106/FF N7:0/TT C001A/TT io 0
C4 8A 5 NNC: FF N0:106/TT N0:0/TT C001A/TT io 0
EF BC 91 EF BC 92 NNC: FF N12:0/TT N0:0/TT C001A/TT io 0
1 E2 80 82 2 NNC: FF N1:0/FF N2:0/TT C001A/TT io 0
BOM 12 NNC: FF N0:106/TT N0:0/TT C001A/TT io 0
1.5 C3 DDDC: FF D1.5:0/FF D0:106/FT D0:0/TT C001A/TT io 0
2 sp C3 DDDC: FF D2:0/FF D0:0/FF D0:106/FT C001A/TT io 0
1 EF BC 8E 5 DDC: FF D1.5:0/TT D0:0/TT C001A/TT io 0
C3 NSC: FF N0:0/FF S2[FFFD 001A]/TT C001A/TT io 0
C3 1A b c NSC: FF N0:0/FF S2[FFFD 001A]/TT C001A/FF io 0
C3 1A b c NLC: FF N0:0/FF L2[FFFD 001A]/FF C0062/FF io 0
C3 1A b c NCSC: FF N0:0/FF CFFFD/FT S0[]/TT C001A/FF io 0
C3 1A b c NCCC: FF N0:0/FF CFFFD/FT C001A/TT C001A/FF io 0
C3 1A b c NAAA: FF N0:0/FF A3F/FT A1A/TT A1A/FF io 0
C3 1A b c NNC: FF N0:0/FF N0:106/FT C001A/FF io 0
C3 1A b c NNNC: FF N0:0/FF N0:106/FT N0:0/TT C001A/FF io 0
C3 1A b LF c NRCC: FF N0:0/FF R/FF C0062/FF C000A/FF io 0
127 a F0 9F 98 80 b CCCC: FF CD83D/FF CDE00/FF C0062/TT C001A/TT io 0
126 a F0 9F 98 80 b CCCC: FF CD83D/FF CDE00/FF C0062/TT C001A/TT io 0
127 a C3 CCC: FF CFFFD/FT C001A/TT C001A/TT io 0
127 a C3 RCC: FF R/FF CFFFD/FT C001A/TT io 0
126 a 32 E2 82 sp 5 NNC: FF N0:106/TT N0:0/TT C001A/TT io 0
small: a b c F0 9F 98 80 d CCCCCC: FF C0061/FF C0062/FF C0063/FF CD83D/FF CDE00/FF C0064/TT io 0
small: a b c C3 CCCCC: FF C0061/FF C0062/FF C0063/FF CFFFD/FT C001A/TT io 0
small: a b c C3 CCRCC: FF C0061/FF C0062/FF R/FF CFFFD/FT C001A/TT io 0
small: 1 2 3 sp E2 82 NNNC: FF N123:0/FF N0:0/FF N0:106/FT C001A/TT io 0
a LF b CCC: FF C0061/FF C000A/FF C0062/TT io 0
a LF b CCC: FF C0061/FT C000A/FF C0062/TT io 0
a CR LF b CCCC: FF C0061/FT C000D/FF C000A/FF C0062/TT io 0
a CR LF b CCCC: FF C0061/FF C000D/FT C000A/FF C0062/TT io 0
a LF b SSLL: FF S1[0061]/FF S0[]/FF L0[]/FF L1[0062]/TT io 0
a LF b SSLL: FF S1[0061]/FT S0[]/FT L0[]/FF L1[0062]/TT io 0
LF LF b CCC: FF C000A/FF C000A/FF C0062/TT io 0
LF LF b CCC: FT C000A/FT C000A/FF C0062/TT io 0
a LF b CCC: FF C0061/FF C000A/FF C0062/TT io 0
a LF b CCC: FF C0061/FT C000A/FF C0062/TT io 0
a CR LF b CCCC: FF C0061/FT C000D/FF C000A/FF C0062/TT io 0
a CR LF b CCCC: FF C0061/FF C000D/FT C000A/FF C0062/TT io 0
a LF CR LF b SRSRS: FF S1[0061]/FF R/FT S0[]/FT R/FF S1[0062]/TT io 0
a LF CR LF b SRSRS: FF S1[0061]/FT R/FF S0[]/FF R/FF S1[0062]/TT io 0
12 LF 5 NNN: FF N12:0/FF N5:0/TT N0:0/TT io 0
12 LF 5 NNN: FF N12:0/FT N5:0/TT N0:0/TT io 0
*)
