program ListAfterOrdinalRequired;
{ A bracketed list whose first element is no ordinal, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: E2010 After
  E2001 for Exit of a List of Lists", its probes): E2001 at the first, the later elements checked as Integers, and the
  list a set of Integer, which its context checks: E2010 naming its type and 'Set' where that is no set of an integer
  type, Exit's value, an assignment's and a parameter's alike (Exit([[9], [10, 11]]) of an array of arrays, which
  dcc64 takes as a set's list there). Its flood control leaves out an error within 10 columns of the one before it on
  its line (Exit([[1], [2]]) E2001 alone). Written for these checks. }
{$APPTYPE CONSOLE}

type
  TCharSet = set of AnsiChar;
  TByteSet = set of Byte;
  TInts = array of Integer;
  TM = array of TInts;

var
  CS: TCharSet;
  BS: TByteSet;
  V: Variant;
  I: Integer;
  S: string;

function Matrix: TM;
begin
  Exit([[9], [10, 11]]);
end;

function Pair: TM;
begin
  Exit([[1], [2]]);
end;

function Rows: TM;
begin
  Exit([[1], [2], [3], [4]]);
end;

function Spaced: TM;
begin
  Exit([[9],                     [10, 11]]                    );
end;

function Chars: TCharSet;
begin
  Exit([V, 1, 2, 3, 4, 5]);
end;

function Ints: TInts;
begin
  Exit([[1], [2], [3], [4]]);
end;

procedure TakeSet(const X: TCharSet);
begin
end;

procedure TakeInt(X: Integer);
begin
end;

begin
  CS := [V, 'b', 'c', 'd', 'e', 'f'];
  CS := [V, 1, 2, 3, 4, 5, 6, 'a'];
  CS := [1.5, 1, 2, 3, 4, 5, 6];
  S := [1.5,                    1];
  BS := [V, 1, 2, 3, 4, 5, 6];
  I := [V,                    1];
  TakeSet([V,                   1]);
  TakeInt([V,                   1]);
end.
