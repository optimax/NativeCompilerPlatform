program UTF8ShortStringLengths;
{ UTF8EncodeToShortString of texts about a short string's length, as dcc64 37.0's program gives them (TO-DO-PAS "Native
  Pascal: UTF8EncodeToShortString of a Text Too Long for a Short String, Empty as dcc64's", its probes): of up to 254
  bytes all of them, of 255 cut before the first character whose bytes do not fit in 254, of more none; a byte string's
  too. }

{$APPTYPE CONSOLE}

var
  S: string;
  SS: ShortString;
  R: RawByteString;
  I: Integer;
begin
  S := StringOfChar('a', 255);
  Write(Length(UTF8EncodeToShortString(S)));
  S := StringOfChar('a', 256);
  Write(' ', Length(UTF8EncodeToShortString(S)));
  S := StringOfChar('a', 253) + #$E9;
  Write(' ', Length(UTF8EncodeToShortString(S)));
  S := StringOfChar('a', 254) + #$E9;
  Write(' ', Length(UTF8EncodeToShortString(S)));
  S := StringOfChar('a', 1000);
  WriteLn(' ', Length(UTF8EncodeToShortString(S)));
  S := StringOfChar(Char($E9), 127);
  Write(Length(UTF8EncodeToShortString(S)));
  S := StringOfChar(Char($E9), 128);
  Write(' ', Length(UTF8EncodeToShortString(S)));
  S := StringOfChar(Char($20AC), 85);
  Write(' ', Length(UTF8EncodeToShortString(S)));
  S := StringOfChar(Char($20AC), 86);
  Write(' ', Length(UTF8EncodeToShortString(S)));
  S := '';
  WriteLn(' ', Length(UTF8EncodeToShortString(S)));
  S := 'abc' + #$E9;
  SS := UTF8EncodeToShortString(S);
  Write(Length(SS), ':');
  for I := 1 to Length(SS) do Write(' ', Ord(SS[I]));
  WriteLn;
  R := StringOfChar(AnsiChar('b'), 300);
  Write(Length(UTF8EncodeToShortString(R)));
  R := StringOfChar(AnsiChar('b'), 200);
  Write(' ', Length(UTF8EncodeToShortString(R)));
  SS := 'x';
  SS := UTF8EncodeToShortString(StringOfChar('c', 400));
  WriteLn(' ', Length(SS));
end.

(* Output:
254 0 253 0 0
254 0 252 0 0
5: 97 98 99 195 169
0 200 0
*)
