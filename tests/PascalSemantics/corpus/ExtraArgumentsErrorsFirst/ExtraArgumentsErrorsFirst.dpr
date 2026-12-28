program ExtraArgumentsErrorsFirst;

{$APPTYPE CONSOLE}

// A System routine given more arguments than it takes, an argument of the wrong type before the first one too many, as
// dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as
// dcc64", its probes): the argument's error (E2008) before the "')' expected" at the comma before the extra argument,
// which the rule for errors close together then leaves out; Include's and Exclude's "')' expected" alone; Str's after
// it, its W1057 and E2064 for the constant given as its string. dcc64's lines. Written for these checks.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;

procedure R401; begin
  Delete(S, 1, 'x', 2);
end;
procedure R402; begin
  J := 'b';
end;
procedure R501; begin
  Include(SS, 'x', 2);
end;
procedure R502; begin
  J := 'b';
end;
procedure R601; begin
  Insert('a', S, 'x', 2);
end;
procedure R602; begin
  J := 'b';
end;
procedure R701; begin
  SetLength(S, 'x', 2);
end;
procedure R702; begin
  J := 'b';
end;
procedure R801; begin
  FillChar(B, 'x', 0, 2);
end;
procedure R802; begin
  J := 'b';
end;
procedure R901; begin
  S := Copy(S, 'x', 1, 2);
end;
procedure R902; begin
  J := 'b';
end;
procedure T101; begin
  Val(S, J, 'x', 2);
end;
procedure T102; begin
  J := 'b';
end;
procedure T201; begin
  Inc(J, 'x', 2);
end;
procedure T202; begin
  J := 'b';
end;
procedure T301; begin
  Exclude(SS, 'x', 2);
end;
procedure T302; begin
  J := 'b';
end;
procedure T401; begin
  Str(J, 'x', 2);
end;
procedure T402; begin
  J := 'b';
end;

begin
end.
