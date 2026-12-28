program EnumerationAmongFieldNames;

{$APPTYPE CONSOLE}

// An enumeration among a record's field's names, after a name without its colon, read as dcc64 37.0 reads it (TO-DO-PAS
// "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its
// probes): its elements declared, Integer among them, so that a variable declared J: Integer later is "'..' expected", and
// J the subrange of that element alone, of the enumeration, E2010 'Enumeration' for a character given to it; so too an
// ordinal constant without '..' and its high bound as a variable's type, its subrange of the constant's type, E2010
// 'Integer', 'Char' or 'Boolean'. dcc64's lines. Written for these checks.

type
  TF = Byte;
  TR = record
    V W (E, F: Integer): TF;
  end;

var
  J: Integer;
  K: Byte;
  L: 5;
  M: 'x';
  N: True;
begin
  J := 'a';
  K := 'b';
  L := 'c';
  M := 1;
  N := 'd';
end.
