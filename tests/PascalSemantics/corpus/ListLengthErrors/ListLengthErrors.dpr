program ListLengthErrors;

{ Length, High and Low of bracketed lists that dcc64 37.0 refuses (TO-DO-PAS "Native Pascal: Length of a Bracketed List
  or a List Join", its probes): of a list in parentheses or a join in parentheses, a set, E2008, and of a list with a
  range, in any joined list too; of a join with - or * E2015; an element's own error; the Int64 they are given to a
  string E2010; High of a join E2029 at its operator, where dcc64's reading stops. Written for these checks. }

{$APPTYPE CONSOLE}

var
  S: string;

begin
  Writeln(Length(([1, 2])));
  Writeln(High(([1, 2, 3])));
  Writeln(Low(([1, 2])));
  Writeln(Length(([1] + [2])));
  Writeln(Length([1..5]));
  Writeln(Length([1..2, 3]));
  Writeln(High([1..2]));
  Writeln(Low([1..2]));
  Writeln(Length([1] + [2..3]));
  Writeln(Length([1] - [2]));
  Writeln(Length([1] * [2]));
  Writeln(Length([1] + [2] * [3]));
  Writeln(Length([Missing]));
  S := Length([1, 2]);
  S := High([1, 2]);
  S := Low([1, 2]);
  Writeln(High([1] + [2]));
end.
