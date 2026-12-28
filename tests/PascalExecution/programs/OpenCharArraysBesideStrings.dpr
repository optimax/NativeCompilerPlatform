program OpenCharArraysBesideStrings;
{ An open array of characters beside a string or a character in + and the comparisons, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: An Open Array of Characters Beside a String or a Character, as dcc64"): its characters up to its first
  #0 or all of them, as an array of characters from 0, beside a string, a string constant, a WideString, an AnsiString, a
  UTF8String, a short string and an AnsiChar, compared and joined in either order, in a chain of joins too; an array of
  AnsiChar joined with a character, a wide constant (narrowed as dcc64 narrows it), another array of AnsiChar or a
  static one, an AnsiString. Two open arrays of Char compared are always equal, whatever they hold; two of AnsiChar
  compare all their characters, #0 among them. An empty array is no characters. The same at -O0 and -O2. }

{$APPTYPE CONSOLE}

const
  KW = #300;

var
  S: string;
  AnS: AnsiString;
  SS: ShortString;
  WS: WideString;
  U8: UTF8String;
  CA: array[0..3] of Char;
  CB: array[0..2] of Char;
  NA: array[0..4] of AnsiChar;
  NB: array[0..1] of AnsiChar;
  N1: array[1..3] of AnsiChar;
  NZ: array[0..2] of AnsiChar;

procedure Compare(const A, A2: array of Char; const AA, AA2: array of AnsiChar);
var
  RA: AnsiString;
begin
  WriteLn('open ', A = A2, ' ', A <> A2, ' ', A < A2, ' ', A > A2, ' ', A <= A2, ' ', A >= A2);
  WriteLn('ansi ', AA = AA2, ' ', AA <> AA2, ' ', AA < AA2, ' ', AA > AA2, ' ', AA <= AA2, ' ', AA >= AA2);
  S := 'ab';
  WriteLn('string ', A = S, ' ', A <> S, ' ', A < S, ' ', A > S, ' ', S < A, ' ', S >= A, ' ', A = 'ab', ' ', 'abc' > A);
  WriteLn('join [', A + S, '] [', S + A, '] [', A + 'xy', '] [', 'xy' + A, '] ', Length(A + S));
  AnS := 'ab';
  WriteLn('AnsiString ', AA = AnS, ' ', AA < AnS, ' ', AnS = AA, ' [', AA + AnS, '] [', AnS + AA, ']');
  WriteLn('ansi string ', AA = S, ' ', S = AA, ' [', AA + S, '] [', S + AA, ']');
  WriteLn('ansi constant ', AA = 'ab', ' [', AA + 'x', '] [', 'x' + AA, '] [', AA + AA2, '] [', AA + 'xy', ']');
  SS := 'ab';
  WriteLn('short ', AA = SS, ' ', SS = AA, ' [', AA + SS, '] [', SS + AA, ']');
  WS := 'ab';
  WriteLn('WideString ', A = WS, ' ', WS = A, ' [', A + WS, '] [', WS + A, '] ', AA = WS, ' [', AA + WS, ']');
  U8 := 'ab';
  WriteLn('UTF8String ', A = U8, ' ', AA = U8, ' [', A + U8, '] [', AA + U8, ']');
  WriteLn('AnsiChar ', AA = AnsiChar('a'), ' [', AA + AnsiChar('q'), '] [', AnsiChar('q') + AA, ']');
  RA := AA + KW;
  WriteLn('narrowed [', RA, '] [', KW + AA, ']');
  WriteLn('chain [', A + S + A, '] [', AA + AA2 + S, '] [', S + AA + AA2, ']');
  WriteLn('static [', AA + N1, '] [', N1 + AA, '] [', NZ + AA, '] [', AA + NZ, ']');
end;

begin
  CA[0] := 'a'; CA[1] := 'b'; CA[2] := #0; CA[3] := 'z';
  CB[0] := 'z'; CB[1] := 'z'; CB[2] := 'z';
  NA[0] := 'a'; NA[1] := 'b'; NA[2] := #0; NA[3] := 'z'; NA[4] := 'z';
  NB[0] := 'q'; NB[1] := 'r';
  N1[1] := 'u'; N1[2] := 'v'; N1[3] := 'w';
  NZ[0] := 'x'; NZ[1] := #0; NZ[2] := 'y';
  Compare(CA, CB, NA, NB);
  Compare(CB, CA, NB, NA);
  Compare(['a', 'b'], ['a', 'b', 'c'], ['a', 'b'], ['a']);
  Compare(CA, CA, NA, NA);
  Compare([], [], [], []);
  Compare(['a', #0, 'b'], ['c'], ['c', #0], ['c']);
end.

(* Output:
open TRUE FALSE FALSE FALSE TRUE TRUE
ansi FALSE TRUE TRUE FALSE TRUE FALSE
string TRUE FALSE FALSE FALSE FALSE TRUE TRUE TRUE
join [abab] [abab] [abxy] [xyab] 4
AnsiString TRUE FALSE TRUE [abab] [abab]
ansi string TRUE TRUE [abab] [abab]
ansi constant TRUE [abx] [xab] [abqr] [abxy]
short TRUE TRUE [abab] [abab]
WideString TRUE TRUE [abab] [abab] TRUE [abab]
UTF8String TRUE TRUE [abab] [abab]
AnsiChar FALSE [abq] [qab]
narrowed [abI] [Iab]
chain [ababab] [abqrab] [ababqr]
static [abuvw] [uvwab] [xab] [abx]
open TRUE FALSE FALSE FALSE TRUE TRUE
ansi FALSE TRUE FALSE TRUE FALSE TRUE
string FALSE TRUE FALSE TRUE TRUE FALSE FALSE FALSE
join [zzzab] [abzzz] [zzzxy] [xyzzz] 5
AnsiString FALSE FALSE FALSE [qrab] [abqr]
ansi string FALSE FALSE [qrab] [abqr]
ansi constant FALSE [qrx] [xqr] [qrab] [qrxy]
short FALSE FALSE [qrab] [abqr]
WideString FALSE FALSE [zzzab] [abzzz] FALSE [qrab]
UTF8String FALSE FALSE [zzzab] [qrab]
AnsiChar FALSE [qrq] [qqr]
narrowed [qrI] [Iqr]
chain [zzzabzzz] [qrabab] [abqrab]
static [qruvw] [uvwqr] [xqr] [qrx]
open TRUE FALSE FALSE FALSE TRUE TRUE
ansi FALSE TRUE FALSE TRUE FALSE TRUE
string TRUE FALSE FALSE FALSE FALSE TRUE TRUE TRUE
join [abab] [abab] [abxy] [xyab] 4
AnsiString TRUE FALSE TRUE [abab] [abab]
ansi string TRUE TRUE [abab] [abab]
ansi constant TRUE [abx] [xab] [aba] [abxy]
short TRUE TRUE [abab] [abab]
WideString TRUE TRUE [abab] [abab] TRUE [abab]
UTF8String TRUE TRUE [abab] [abab]
AnsiChar FALSE [abq] [qab]
narrowed [abI] [Iab]
chain [ababab] [abaab] [ababa]
static [abuvw] [uvwab] [xab] [abx]
open TRUE FALSE FALSE FALSE TRUE TRUE
ansi TRUE FALSE FALSE FALSE TRUE TRUE
string TRUE FALSE FALSE FALSE FALSE TRUE TRUE TRUE
join [abab] [abab] [abxy] [xyab] 4
AnsiString TRUE FALSE TRUE [abab] [abab]
ansi string TRUE TRUE [abab] [abab]
ansi constant TRUE [abx] [xab] [abab] [abxy]
short TRUE TRUE [abab] [abab]
WideString TRUE TRUE [abab] [abab] TRUE [abab]
UTF8String TRUE TRUE [abab] [abab]
AnsiChar FALSE [abq] [qab]
narrowed [abI] [Iab]
chain [ababab] [ababab] [ababab]
static [abuvw] [uvwab] [xab] [abx]
open TRUE FALSE FALSE FALSE TRUE TRUE
ansi TRUE FALSE FALSE FALSE TRUE TRUE
string FALSE TRUE TRUE FALSE FALSE TRUE FALSE TRUE
join [ab] [ab] [xy] [xy] 2
AnsiString FALSE TRUE FALSE [ab] [ab]
ansi string FALSE FALSE [ab] [ab]
ansi constant FALSE [x] [x] [] [xy]
short FALSE FALSE [ab] [ab]
WideString FALSE FALSE [ab] [ab] FALSE [ab]
UTF8String FALSE FALSE [ab] [ab]
AnsiChar FALSE [q] [q]
narrowed [I] [I]
chain [ab] [ab] [ab]
static [uvw] [uvw] [x] [x]
open TRUE FALSE FALSE FALSE TRUE TRUE
ansi FALSE TRUE FALSE TRUE FALSE TRUE
string FALSE TRUE TRUE FALSE FALSE TRUE FALSE TRUE
join [aab] [aba] [axy] [xya] 3
AnsiString FALSE FALSE FALSE [cab] [abc]
ansi string FALSE FALSE [cab] [abc]
ansi constant FALSE [cx] [xc] [cc] [cxy]
short FALSE FALSE [cab] [abc]
WideString FALSE FALSE [aab] [aba] FALSE [cab]
UTF8String FALSE FALSE [aab] [cab]
AnsiChar FALSE [cq] [qc]
narrowed [cI] [Ic]
chain [aaba] [ccab] [abcc]
static [cuvw] [uvwc] [xc] [cx]
*)
