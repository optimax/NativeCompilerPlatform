unit Corpus.Errors.Types;
{ Broken types (TO-DO-PAS "Aster: The Parser Corpus and Checks"). Written for these checks: each error gives dcc64's
  diagnostics; TOpen's missing end makes the types after it fields of TOpen, as dcc64 reads them. }

interface

type
  TOpen = class
    FValue: Integer;
    procedure Show;

  TNext = record
    X, Y: Integer;
  end;

  TBadField = class
    FValue Integer;
    FOther: string;
  end;

  TBadEnum = (Red, , Blue);

  TBadArray = array[0..9 of Integer;

  TFine = class
    procedure Run;
  end;

implementation

procedure TOpen.Show;
begin
end;

procedure TFine.Run;
begin
end;

end.
