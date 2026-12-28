program OpenStringErrors;

{ A var ShortString parameter as an open string (TO-DO-PAS "Native Pascal: A var ShortString Parameter as an Open String"),
  as dcc64 37.0 takes it: under $P+ (its default) and declared OpenString it takes any short string variable (a string[N], a
  field, an element, another open string; nothing reported), a variable of another type E2010 naming 'OpenString', a
  constant E2192, any other value E2197; an out ShortString, a var string[N] and a var ShortString under $P- are no open
  strings (E2033). }

{$APPTYPE CONSOLE}

type
  TS10 = string[10];
  TRec = record
    X: Integer;
    S: string[5];
  end;

procedure Fill(var S: ShortString);
begin
  S := 'a';
end;

procedure FillOpen(var S: OpenString);
begin
  S := 'b';
end;

procedure OutFill(out S: ShortString);
begin
  S := 'c';
end;

procedure Fill10(var S: TS10);
begin
  S := 'd';
end;

{$P-}
procedure FillClosed(var S: ShortString);
begin
  S := 'e';
end;
{$P+}

function GetS: ShortString;
begin
  Result := 'f';
end;

procedure Forward(var S: ShortString; const C: ShortString);
begin
  Fill(S);
  FillOpen(S);
  Fill(C);
end;

const
  Typed: ShortString = 'g';

var
  A: ShortString;
  B: TS10;
  C: string[3];
  R: TRec;
  Rows: array[1..2] of TS10;
  L: string;
  AS1: AnsiString;
  I: Integer;
  CA: array[0..10] of AnsiChar;
begin
  Fill(A);
  Fill(B);
  Fill(C);
  Fill(R.S);
  Fill(Rows[2]);
  FillOpen(C);
  Fill(R);
  Fill(L);
  Fill(AS1);
  Fill(I);
  Fill(CA);
  FillOpen(L);
  Fill('abc');
  Fill(5);
  Fill(A + A);
  Fill(GetS);
  Fill(GetS());
  Fill(Typed);
  OutFill(B);
  Fill10(C);
  FillClosed(B);
  FillClosed(A);
end.
