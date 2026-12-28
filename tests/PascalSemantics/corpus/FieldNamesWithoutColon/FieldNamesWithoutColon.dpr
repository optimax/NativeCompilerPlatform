program FieldNamesWithoutColon;

{$APPTYPE CONSOLE}

// A field's or a variable's names without the colon before their type, which dcc64 37.0 reads as a type after the
// first name (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its
// probes): "',' or ':' expected" at the second name, the type read from there (a subrange, an enumeration), then the
// colon after it "';' expected" by the rule for errors close together, the type after the colon skipped; where no colon
// follows, the name after the type E1030; a parenthesis after the first name "',' or ':' expected", the enumeration
// read as the type. dcc64's lines. Written for these checks.

type
  TF = Byte;
  TR = record
    V W 5..99999999 : TF;
    X: Integer;
  end;
  TS = record
    V W (AAAAA, BBBBBB) TF;
  end;

var
  A B (CCCCCC, DDDDDDDD): TF;
  K: Integer;

begin
  K := 'a';
end.
