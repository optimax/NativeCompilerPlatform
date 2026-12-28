library LibraryBlockWithoutBegin;

// A library whose block has no begin, its exports before end., as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: What
// Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes): no error; H2164 for a variable that no
// routine names, none for one a routine assigns. dcc64's lines. Written for these checks.

var
  J: Integer;
  K: Integer;

procedure Q;
begin
  K := 1;
end;

exports Q;

end.
