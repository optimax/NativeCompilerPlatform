program VariantRangeLabel;

{ A range as a variant part's label: E2029 at its '..', as dcc64 37.0 reads no range there (TO-DO-PAS "Native Pascal: A
  Variant Part's Tags Checked as dcc64"). dcc64's reading loses its way after it, its next errors where it finds the
  record's end; written on one line, they are within the ten columns of its flood control, left out. }

{$APPTYPE CONSOLE}

type
  RRange = record
    case Integer of
      1..3:();end;

var
  X: RRange;
begin
  Writeln(SizeOf(X));
end.
