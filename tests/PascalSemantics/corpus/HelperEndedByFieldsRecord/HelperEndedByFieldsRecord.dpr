program HelperEndedByFieldsRecord;

{$APPTYPE CONSOLE}

// A record helper's end missing before a record type, or a field of a record type in a helper, read as dcc64 37.0 reads
// them (TO-DO-PAS "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as
// dcc64", its probes): record after a field's name and its = or colon is skipped, the record's fields are the helper's
// (E2599 each), and the record's end is the helper's, so that the method after it is a routine of the program's, its end
// its block's, its begin missing without a diagnostic after the errors before it, and the method's implementation E2003.
// dcc64's lines. Written for these checks.

type
  TR = record
    J: Integer;
  end;
  TH1 = record helper for TR
    procedure A;
    TBar = record
    K: Integer;
    L: Integer;
    end;
    procedure B1;
  end;

type
  TH2 = record helper for TR
    procedure A;
    TBar = record
    end;
    procedure B2;
  end;

type
  TH3 = record helper for TR
    procedure A;
    K: record L: Integer; end;
    procedure B3;
  end;

type
  TH4 = record helper for TR
    procedure A;
    K: record
    procedure C;
    end;
    procedure B4;
  end;

procedure TH1.A; begin end;
procedure TH1.B1; begin end;
procedure TH2.A; begin end;
procedure TH2.B2; begin end;
procedure TH3.A; begin end;
procedure TH3.B3; begin end;
procedure TH4.A; begin end;
procedure TH4.B4; begin end;

var
  J: Integer;
begin
  J := 'a';
end.
