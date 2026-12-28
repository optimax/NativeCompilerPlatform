program StringConstantsTruncated;

{ A string constant longer than the short string type it is given to, which dcc64 37.0 cuts to its length and warns of
  (TO-DO-PAS "Native Pascal: W1014 for a String Constant Cut to a Short String"): W1014 "String constant truncated to fit
  STRING[N]" assigned, passed, as a default parameter, a result, a typed constant's, an initialized variable's, a
  record field's and an array element's value, a constant's name and a folded join too, after the W1062s of a character
  the ANSI code page holds no byte for; nothing for one that fits, a single character or a long string; none where
  STRING_CONST_TRUNCED is switched off. }

{$APPTYPE CONSOLE}

type
  TS5 = string[5];
  TS1 = string[1];
  TRec = record
    F: TS5;
  end;

const
  K8 = 'abcdefgh';
  K5 = 'abcde';
  KW = #300;
  KT5: TS5 = 'abcdefgh';
  KT5b: TS5 = 'abcde';
  KR: TRec = (F: 'abcdefghij');
  KArr: array[0..1] of TS5 = ('abcdefg', 'ab');

var
  S5: TS5;
  S1: TS1;
  S: string;
  V5: TS5 = 'abcdefgh';
  R: TRec;

procedure T5(X: TS5); begin end;
procedure C5(const X: TS5); begin end;
procedure D5(X: TS5 = 'abcdefgh'); begin end;

function F5: TS5;
begin
  Result := 'abcdefgh';
  Exit('abcdefghi');
end;

begin
  S5 := 'abcdefgh';
  S5 := 'abcde';
  S5 := 'abcdef';
  S5 := 'abcdefgh' + #300;
  S5 := 'abc' + 'defgh';
  S5 := K8;
  S5 := K5;
  S5 := K8 + K5;
  S5 := 'abcdefgh' + KW;
  S5 := 'a';
  S5 := #300;
  S1 := 'ab';
  S1 := 'a';
  T5('abcdefgh');
  C5('abcdefgh');
  T5(K8);
  R.F := 'abcdefgh';
  S5 := ('abcdefgh');
  S := 'abcdefgh';
  S5 :=
    'abcdefgh';
  {$WARN STRING_CONST_TRUNCED OFF}
  S5 := 'abcdefgh';
  {$WARN STRING_CONST_TRUNCED ON}
  S5 := 'ijklmnop';
end.
