program ShortStringTypecasts;

// A typecast of a short string variable to a short string type (TS5(SS) of a ShortString, a field, P^) keeps the
// variable's length byte and characters, all of them where the type is shorter, as dcc64 37.0 reads them (TO-DO-PAS
// "Native Pascal: A Short String Typecast to a Shorter Type Keeping Its Characters, as dcc64", its probes): its Length,
// written, compared, joined (a short join cut to the characters its type may hold, TS5(SS) + '!' 6), converted to a string
// or an AnsiString, Pos, Copy and Concat of it, given to a ShortString or a const ShortString parameter, all 7 characters
// of a ShortString holding 7; given to a variable, a parameter or a result of its own type or a shorter one, and over a
// for-in loop, its type's 5. A typecast of a join or of a constant is cut to the type's length (TS5('abcdefgh') 'abcde').
// dcc64 37.0 prints the same, built with {$O-} and {$O+}.

{$APPTYPE CONSOLE}

type
  TS5 = string[5];
  TS3 = string[3];
  TS10 = string[10];
  TRec = record
    S: ShortString;
  end;

const
  K = TS5('abcdefgh');
  K2: ShortString = TS5('abcdefgh');

var
  SS, SS2: ShortString;
  S10: TS10;
  S5: TS5;
  S3: TS3;
  S: string;
  A: AnsiString;
  P: ^ShortString;
  R: TRec;
  C: AnsiChar;
  I, N: Integer;

procedure TakeSS(const X: ShortString); begin WriteLn('TakeSS ', Length(X), ' ', X); end;
procedure TakeS5(const X: TS5); begin WriteLn('TakeS5 ', Length(X), ' ', X); end;
procedure TakeVal5(X: TS5); begin WriteLn('TakeVal5 ', Length(X), ' ', X); end;
procedure TakeStr(const X: string); begin WriteLn('TakeStr ', Length(X), ' ', X); end;
function Get5: TS5; begin Result := TS5(SS); end;
function GetSS: ShortString; begin Result := TS5(SS); end;

begin
  SS := 'opqrstu';
  WriteLn('Length ', Length(TS5(SS)));
  WriteLn('Write ', TS5(SS));
  SS2 := TS5(SS); WriteLn('SS2 ', Length(SS2), ' ', SS2);
  S5 := TS5(SS); WriteLn('S5 ', Length(S5), ' ', S5);
  S3 := TS5(SS); WriteLn('S3 ', Length(S3), ' ', S3);
  S := string(TS5(SS)); WriteLn('S ', Length(S), ' ', S);
  A := TS5(SS); WriteLn('A ', Length(A), ' ', A);
  TakeSS(TS5(SS));
  TakeS5(TS5(SS));
  TakeVal5(TS5(SS));
  TakeStr(string(TS5(SS)));
  S5 := Get5; WriteLn('Get5 ', Length(S5), ' ', S5);
  SS2 := GetSS; WriteLn('GetSS ', Length(SS2), ' ', SS2);
  I := 7;
  WriteLn('Char7 ', TS5(SS)[I]);
  WriteLn('Join ', TS5(SS) + '!');
  WriteLn('Join2 ', TS5(SS) + TS5(SS));
  WriteLn('JoinSS ', SS + TS5(SS));
  WriteLn('Eq ', TS5(SS) = 'opqrstu', ' ', TS5(SS) = 'opqrs');
  WriteLn('Cmp ', TS5(SS) > 'opqrs', ' ', TS5(SS) < 'opqrsz');
  WriteLn('Low ', Low(TS5(SS)), ' High ', High(TS5(SS)), ' SizeOf ', SizeOf(TS5(SS)));
  WriteLn('Pos ', Pos('u', TS5(SS)));
  WriteLn('Copy ', Copy(TS5(SS), 1, 10));
  SS2 := Copy(TS5(SS), 1, 10); WriteLn('CopySS ', Length(SS2), ' ', SS2);
  S5 := Copy(TS5(SS), 1, 10); WriteLn('CopyS5 ', Length(S5), ' ', S5);
  WriteLn('CopyLen ', Length(Copy(TS5(SS), 2, 10)));
  WriteLn('Concat ', Length(Concat(TS5(SS))), ' ', Concat(TS5(SS)));
  WriteLn('TS3 ', Length(TS3(SS)), ' ', TS3(SS));
  WriteLn('Paren ', Length((TS5(SS))), ' ', (TS5(SS)));
  N := 0;
  for C in TS5(SS) do Inc(N);
  WriteLn('ForIn ', N);
  S10 := 'abcdefghij';
  WriteLn('S10 ', Length(TS5(S10)), ' ', TS5(S10));
  SS2 := TS3(S10); WriteLn('SS2b ', Length(SS2), ' ', SS2);
  WriteLn('Long ', Length(TS10(SS)), ' ', TS10(SS));
  WriteLn('SSof5 ', Length(ShortString(TS5(SS))), ' ', ShortString(TS5(SS)));
  S5 := 'abc';
  WriteLn('Up ', Length(TS10(S5)), ' ', TS10(S5));
  New(P); P^ := 'vwxyz12';
  WriteLn('Ptr ', Length(TS5(P^)), ' ', TS5(P^));
  Dispose(P);
  R.S := 'klmnopqr';
  WriteLn('Field ', Length(TS5(R.S)), ' ', TS5(R.S));
  WriteLn('JoinCast ', TS5(SS + 'xy'), ' ', Length(TS5(SS + 'xy')));
  WriteLn('Lit ', TS5('abcdefgh'));
  SS2 := TS5('abcdefgh'); WriteLn('LitSS ', SS2);
  WriteLn('K ', K, ' K2 ', K2);
end.

(* Output:
Length 7
Write opqrstu
SS2 7 opqrstu
S5 5 opqrs
S3 3 opq
S 7 opqrstu
A 7 opqrstu
TakeSS 7 opqrstu
TakeS5 5 opqrs
TakeVal5 5 opqrs
TakeStr 7 opqrstu
Get5 5 opqrs
GetSS 7 opqrstu
Char7 u
Join opqrst
Join2 opqrstuopq
JoinSS opqrstuopqrstu
Eq TRUE FALSE
Cmp TRUE TRUE
Low 0 High 5 SizeOf 6
Pos 7
Copy opqrstu
CopySS 7 opqrstu
CopyS5 5 opqrs
CopyLen 6
Concat 7 opqrstu
TS3 7 opqrstu
Paren 7 opqrstu
ForIn 5
S10 10 abcdefghij
SS2b 10 abcdefghij
Long 7 opqrstu
SSof5 7 opqrstu
Up 3 abc
Ptr 7 vwxyz12
Field 8 klmnopqr
JoinCast opqrs 5
Lit abcde
LitSS abcde
K abcde K2 abcde
*)
