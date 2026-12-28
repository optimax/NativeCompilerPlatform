program WriteWidthsNearLow;

{ Write widths at and near Low(Integer), as dcc64 37.0 writes them (TO-DO-PAS "Native Pascal: Write Widths Near
  Low(Integer) as dcc64's"; the output is dcc64's), each to a file this program then measures: a Char and an AnsiChar
  alone, where a string's spaces would wrap; a string, a real in fixed notation and a Currency with decimals whose width
  less their length stays below 0, alone; Infinity, -Infinity and NaN EIntOverflow where the width less their text's
  length is below Low(Integer), alone above it. The widths that make about 2^31 spaces in both compilers (a string's, an
  integer's, a real's or a Currency's in scientific notation at Low(Integer)) are left to the probes, too long for a test;
  WriteWidthsCrash holds a Currency's with decimals, which ends dcc64's program. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Math;

const
  Lowest = Low(Integer);

var
  F: Text;
  Name: string;
  Ch: Char;
  AC: AnsiChar;
  S: string;
  R: Double;
  Cu: Currency;

procedure Measure(const What: string);
var
  B: file of Byte;
  Size: Int64;
  Head: string;
  X: Byte;
begin
  AssignFile(B, Name);
  Reset(B);
  Size := FileSize(B);
  Head := '';
  while not Eof(B) and (Length(Head) < 20) do
  begin
    Read(B, X);
    Head := Head + Char(X);
  end;
  CloseFile(B);
  WriteLn(What, ': ', Size, ' [', Head, ']');
end;

procedure Start;
begin
  AssignFile(F, Name);
  Rewrite(F);
end;

procedure Finish(const What: string);
begin
  CloseFile(F);
  Measure(What);
end;

procedure Fail(const What: string; E: Exception);
begin
  CloseFile(F);
  WriteLn(What, ': ', E.ClassName, ' ', E.Message);
  Measure(What + ' written');
end;

var
  W: Integer;
begin
  Name := ChangeFileExt(ParamStr(0), '.widths');
  Ch := 'q';
  AC := 'z';
  S := 'xyz';
  R := 1.5;
  Cu := 12.5;
  W := Lowest;
  Start; Write(F, 'x':W, '|'); Finish('''x'':Low');
  Start; Write(F, Ch:W, '|'); Finish('Ch:Low');
  Start; Write(F, Ch:W + 1, '|'); Finish('Ch:Low+1');
  Start; Write(F, AC:W, '|'); Finish('AC:Low');
  Start; Write(F, AC:W + 1, '|'); Finish('AC:Low+1');
  Start; Write(F, S:W + 8, '|'); Finish('S:Low+8');
  Start; Write(F, True:W + 8, '|'); Finish('True:Low+8');
  Start; Write(F, R:W + 8:2, '|'); Finish('R:Low+8:2');
  Start; Write(F, Cu:W + 5:2, '|'); Finish('Cu:Low+5:2');
  Start; Write(F, Cu:W + 2:0, '|'); Finish('Cu:Low+2:0');
  R := Infinity;
  for W := Lowest to Lowest + 4 do
  begin
    Start;
    try
      Write(F, R:W, '|');
      Finish('Inf:Low+' + IntToStr(W - Lowest));
    except
      on E: Exception do Fail('Inf:Low+' + IntToStr(W - Lowest), E);
    end;
  end;
  for W := Lowest + 2 to Lowest + 4 do
  begin
    Start;
    try
      Write(F, -R:W:2, '|');
      Finish('-Inf:Low+' + IntToStr(W - Lowest) + ':2');
    except
      on E: Exception do Fail('-Inf:Low+' + IntToStr(W - Lowest) + ':2', E);
    end;
  end;
  R := NaN;
  for W := Lowest + 1 to Lowest + 3 do
  begin
    Start;
    try
      Write(F, R:W, '|');
      Finish('NaN:Low+' + IntToStr(W - Lowest));
    except
      on E: Exception do Fail('NaN:Low+' + IntToStr(W - Lowest), E);
    end;
  end;
  DeleteFile(Name);
end.

(* Output:
'x':Low: 2 [x|]
Ch:Low: 2 [q|]
Ch:Low+1: 2 [q|]
AC:Low: 2 [z|]
AC:Low+1: 2 [z|]
S:Low+8: 4 [xyz|]
True:Low+8: 5 [TRUE|]
R:Low+8:2: 5 [1.50|]
Cu:Low+5:2: 6 [12.50|]
Cu:Low+2:0: 3 [12|]
Inf:Low+0: EIntOverflow Integer overflow
Inf:Low+0 written: 0 []
Inf:Low+1: EIntOverflow Integer overflow
Inf:Low+1 written: 0 []
Inf:Low+2: EIntOverflow Integer overflow
Inf:Low+2 written: 0 []
Inf:Low+3: EIntOverflow Integer overflow
Inf:Low+3 written: 0 []
Inf:Low+4: 5 [+Inf|]
-Inf:Low+2:2: EIntOverflow Integer overflow
-Inf:Low+2:2 written: 0 []
-Inf:Low+3:2: EIntOverflow Integer overflow
-Inf:Low+3:2 written: 0 []
-Inf:Low+4:2: 5 [-Inf|]
NaN:Low+1: EIntOverflow Integer overflow
NaN:Low+1 written: 0 []
NaN:Low+2: EIntOverflow Integer overflow
NaN:Low+2 written: 0 []
NaN:Low+3: 4 [Nan|]
*)
