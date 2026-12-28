program FormatBeyondAscii;
{ Format's specifier whose type is a character beyond ASCII (TO-DO-PAS "Native Pascal: Format's Specifier of a
  Character Beyond ASCII, as dcc64"), as dcc64 37.0's: EConvertError where Unicode makes the character a letter or a
  number, and the text ends there where it does not. Of every character from U+0080 to U+FFFF, but the eight letters
  that Unicode assigned after the CLR's tables, which npas's run-time library classifies by (Language Reference,
  section 16, item 111), counted for each 4,096 characters with a sum over the characters that raise; then some
  characters each. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

function KindOf(C: Integer): Char;
var
  S: string;
begin
  try
    S := Format('a%' + Char(C) + 'b', [1]);
    if S = 'a' then
      Result := 'E'
    else
      Result := 'O';
  except
    on EConvertError do
      Result := 'X';
  end;
end;

function Newer(C: Integer): Boolean;
begin
  case C of
    $088F, $0C5C, $0CDC, $A7CE, $A7CF, $A7D2, $A7D4, $A7F1:
      Result := True;
  else
    Result := False;
  end;
end;

procedure Count(First, Last: Integer);
var
  C, Ends, Raises, Others: Integer;
  Sum: Int64;
begin
  Ends := 0;
  Raises := 0;
  Others := 0;
  Sum := 0;
  for C := First to Last do
    if not Newer(C) then
      case KindOf(C) of
        'E': Inc(Ends);
        'X':
          begin
            Inc(Raises);
            Sum := Sum + C * (C mod 97 + 1);
          end;
      else
        Inc(Others);
      end;
  WriteLn(IntToHex(First, 4), '-', IntToHex(Last, 4), ': ends ', Ends, ', raises ', Raises, ', others ', Others,
    ', sum ', Sum);
end;

procedure One(C: Integer);
var
  S: string;
begin
  Write(IntToHex(C, 4), ' ');
  try
    S := Format('<%' + Char(C) + '>', [1]);
    WriteLn('[', S, ']');
  except
    on E: Exception do
      WriteLn(E.ClassName);
  end;
end;

var
  Block: Integer;
begin
  Count($80, $FFF);
  for Block := 1 to 15 do
    Count(Block * $1000, Block * $1000 + $FFF);
  One($A0);
  One($AA);
  One($B2);
  One($BC);
  One($D7);
  One($E9);
  One($660);
  One($2160);
  One($20AC);
  One($3000);
  One($3007);
  One($4E2D);
  One($D800);
  One($E000);
  One($FF10);
  One($FFFD);
end.
(* Output:
0080-0FFF: ends 1505, raises 2460, others 0, sum 223178297
1000-1FFF: ends 866, raises 3230, others 0, sum 939977191
2000-2FFF: ends 3435, raises 661, others 0, sum 322671981
3000-3FFF: ends 572, raises 3524, others 0, sum 2531126144
4000-4FFF: ends 64, raises 4032, others 0, sum 3632052176
5000-5FFF: ends 0, raises 4096, others 0, sum 4509089592
6000-6FFF: ends 0, raises 4096, others 0, sum 5340641228
7000-7FFF: ends 0, raises 4096, others 0, sum 6178129608
8000-8FFF: ends 0, raises 4096, others 0, sum 7007252470
9000-9FFF: ends 0, raises 4096, others 0, sum 7781951789
A000-AFFF: ends 483, raises 3608, others 0, sum 7455300944
B000-BFFF: ends 0, raises 4096, others 0, sum 9463616197
C000-CFFF: ends 0, raises 4096, others 0, sum 10313353517
D000-DFFF: ends 2068, raises 2028, others 0, sum 5421697163
E000-EFFF: ends 4096, raises 0, others 0, sum 0
F000-FFFF: ends 2665, raises 1431, others 0, sum 4616469101
00A0 [<]
00AA EConvertError
00B2 EConvertError
00BC EConvertError
00D7 [<]
00E9 EConvertError
0660 EConvertError
2160 EConvertError
20AC [<]
3000 [<]
3007 EConvertError
4E2D EConvertError
D800 [<]
E000 [<]
FF10 EConvertError
FFFD [<]
*)
