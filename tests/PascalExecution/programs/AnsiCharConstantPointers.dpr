program AnsiCharConstantPointers;

{ A character constant of #128 to #255 given to a character pointer, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: #$80
  Given to a PAnsiChar as dcc64's Byte"): an AnsiChar constant (#$80 to #$FF, #128, a constant's name, AnsiChar($80)) given to
  a PAnsiChar is its own byte, given to a PChar or a PWideChar the character the ANSI code page makes of it (#$80 the euro sign), as
  a string takes it, where npas gave a PAnsiChar '?' for each byte the code page holds another character at (#$80 to #$9F
  but #$81, #$8D, #$8F, #$90 and #$9D); a wide character constant (#$0080, Chr($80)) given to a PAnsiChar is the code page's
  byte, '?' where it has none, as dcc64's, which warns W1062 there. The ANSI code page 1252's, as the tests' machine has it.
  dcc64 37.0 prints the same at -O0 and -O2. }

{$APPTYPE CONSOLE}

const
  C80 = #$80;
  S80 = 'a'#$80#$9F;

procedure ShowA(const Name: string; PA: PAnsiChar);
begin
  Write(Name, ':');
  while PA^ <> #0 do
  begin
    Write(' ', Ord(PA^));
    Inc(PA);
  end;
  WriteLn;
end;

procedure ShowW(const Name: string; P: PChar);
begin
  Write(Name, ':');
  while P^ <> #0 do
  begin
    Write(' ', Ord(P^));
    Inc(P);
  end;
  WriteLn;
end;

procedure InRoutine;
var
  PA: PAnsiChar;
  P: PChar;
begin
  PA := #$80;
  ShowA('routine #$80', PA);
  PA := C80;
  ShowA('routine C80', PA);
  P := #$9F;
  ShowW('routine PChar #$9F', P);
end;

var
  PA: PAnsiChar;
  P: PChar;
  W: PWideChar;
begin
  ShowA('#$80', #$80);
  ShowA('#$81', #$81);
  ShowA('#$82', #$82);
  ShowA('#$83', #$83);
  ShowA('#$84', #$84);
  ShowA('#$85', #$85);
  ShowA('#$86', #$86);
  ShowA('#$87', #$87);
  ShowA('#$88', #$88);
  ShowA('#$89', #$89);
  ShowA('#$8A', #$8A);
  ShowA('#$8B', #$8B);
  ShowA('#$8C', #$8C);
  ShowA('#$8D', #$8D);
  ShowA('#$8E', #$8E);
  ShowA('#$8F', #$8F);
  ShowA('#$90', #$90);
  ShowA('#$91', #$91);
  ShowA('#$92', #$92);
  ShowA('#$93', #$93);
  ShowA('#$94', #$94);
  ShowA('#$95', #$95);
  ShowA('#$96', #$96);
  ShowA('#$97', #$97);
  ShowA('#$98', #$98);
  ShowA('#$99', #$99);
  ShowA('#$9A', #$9A);
  ShowA('#$9B', #$9B);
  ShowA('#$9C', #$9C);
  ShowA('#$9D', #$9D);
  ShowA('#$9E', #$9E);
  ShowA('#$9F', #$9F);
  ShowA('#$A0', #$A0);
  ShowA('#$E9', #$E9);
  ShowA('#$FF', #$FF);
  ShowA('#128', #128);
  ShowA('#$20AC', #$20AC);
  ShowA('C80', C80);
  ShowA('S80', S80);
  ShowA('#$80#$81', #$80#$81);
  ShowA('x#$80', 'x'#$80);
  ShowA('AnsiChar($80)', AnsiChar($80));
  PA := #$80;
  ShowA('PA #$80', PA);
  PA := #$8D;
  ShowA('PA #$8D', PA);
  PA := C80;
  ShowA('PA C80', PA);
  PA := #$0080;
  ShowA('PA #$0080', PA);
  PA := Chr($80);
  ShowA('PA Chr($80)', PA);
  ShowW('PChar #$80', #$80);
  ShowW('PChar #$81', #$81);
  ShowW('PChar #$E9', #$E9);
  ShowW('PChar C80', C80);
  P := #$80;
  ShowW('P #$80', P);
  W := #$9F;
  ShowW('W #$9F', W);
  InRoutine;
end.

(* Output:
#$80: 128
#$81: 129
#$82: 130
#$83: 131
#$84: 132
#$85: 133
#$86: 134
#$87: 135
#$88: 136
#$89: 137
#$8A: 138
#$8B: 139
#$8C: 140
#$8D: 141
#$8E: 142
#$8F: 143
#$90: 144
#$91: 145
#$92: 146
#$93: 147
#$94: 148
#$95: 149
#$96: 150
#$97: 151
#$98: 152
#$99: 153
#$9A: 154
#$9B: 155
#$9C: 156
#$9D: 157
#$9E: 158
#$9F: 159
#$A0: 160
#$E9: 233
#$FF: 255
#128: 128
#$20AC: 128
C80: 128
S80: 97 128 159
#$80#$81: 128 129
x#$80: 120 128
AnsiChar($80): 128
PA #$80: 128
PA #$8D: 141
PA C80: 128
PA #$0080: 63
PA Chr($80): 63
PChar #$80: 8364
PChar #$81: 129
PChar #$E9: 233
PChar C80: 8364
P #$80: 8364
W #$9F: 376
routine #$80: 128
routine C80: 128
routine PChar #$9F: 376
*)
