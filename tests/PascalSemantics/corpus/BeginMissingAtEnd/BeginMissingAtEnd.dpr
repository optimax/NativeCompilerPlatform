program BeginMissingAtEnd;

{$APPTYPE CONSOLE}

// A routine's block that its declarations end at end, its begin missing, read as dcc64 37.0 reads it (TO-DO-PAS "Native
// Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes):
// the end is the block's, "BEGIN expected but END found" (dcc64's text, unquoted) at the token after it where no error
// came before it in the unit, and nothing after one; the next error, a semicolon missing at var, reported all the same.
// A hint before it is no error. dcc64's lines. Written for these checks.

procedure W;
var
  K: Integer;
begin
end;

procedure B;
var
  L: Integer;
end

var
  V: Integer;

procedure C;
end;

procedure D;
  procedure E;
  end;
begin
end;

var
  J: Integer;
begin
  J := 'a';
end.
