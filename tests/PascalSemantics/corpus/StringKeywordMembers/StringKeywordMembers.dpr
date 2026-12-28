program StringKeywordMembers;

{ The keyword string before a dot, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: string.X Refused by the Parser as
  dcc64's"): where no helper in scope extends string, E2029 at the dot, '(' expected (a typecast), whatever follows, the
  statement's other errors left out; a helper of AnsiString does not count. A typecast's value, string(S).X, and a type
  named by an identifier, AnsiString.X, are E2671 where their helper does not give the member. }

{$APPTYPE CONSOLE}

type
  TAnsiHelper = record helper for AnsiString
    class function Make: string; static;
  end;

class function TAnsiHelper.Make: string;
begin
  Result := 'made';
end;

var
  S: string;
  N: Integer;

begin
  S := string.X;
  N := string.Y + 1;
  string.Z;
  N := Length(string.W);
  S := string.Make;
  S := string.X; S := string.Y;
  S := string(S).X;
  S := AnsiString.X;
  S := AnsiString.Make;
  string.Q := 'a';
end.
