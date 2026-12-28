program HelperTypeAfterMissingEnd;

{$APPTYPE CONSOLE}

// A record helper's members where its end is missing before a type, and its fields' types, read as dcc64 37.0 reads them
// (TO-DO-PAS "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as
// dcc64", its probes): after a field's name, an identifier is the next field's name (E2599), and any other token, a colon
// among them, "'END' expected", the tokens after it skipped up to an identifier, a method's word or end; so TBar = Integer;
// is two fields, the second's semicolon "'END' expected", TBar = record and TBar = 5 one, and a field's type's words after
// a colon further fields, by dcc64's rule for errors close together. The methods after them are the helpers'. dcc64's
// lines. Written for these checks.

type
  TR = record
    J: Integer;
  end;
  TH1 = record helper for TR
    procedure A;
    TBar = Integer;
    procedure B;
  end;
  TH2 = record helper for TR
    procedure A;
    TBar = Integer
    K: Integer;
    procedure B;
  end;
  TH3 = record helper for TR
    procedure A;
    TBar = 5;
    procedure B;
  end;
  TH4 = record helper for TR
    procedure A;
    TBar = record
    K: Integer;
    procedure B;
  end;
  TH5 = record helper for TR
    procedure A;
    TBar = Integer;
    TBaz = Integer;
    procedure B;
  end;
  TH6 = record helper for TR
    procedure A;
    TBar
    = Integer;
    procedure B;
  end;
  TH7 = record helper for TR
    procedure A;
    LongFieldNameX: Integer;
    procedure B;
  end;
  TH8 = record helper for TR
    procedure A;
    K: array[0..1] of Integer;
    procedure B;
  end;
  TH9 = record helper for TR
    procedure A;
    K: ^Integer;
    procedure B;
  end;
  TH10 = record helper for TR
    procedure A;
    K:   Byte    Byte    Byte;
    procedure B;
  end;
  TH11 = record helper for TR
    procedure A;
    K: set of Byte;
    procedure B;
  end;

procedure TH1.A; begin end;
procedure TH1.B; begin end;
procedure TH2.A; begin end;
procedure TH2.B; begin end;
procedure TH3.A; begin end;
procedure TH3.B; begin end;
procedure TH4.A; begin end;
procedure TH4.B; begin end;
procedure TH5.A; begin end;
procedure TH5.B; begin end;
procedure TH6.A; begin end;
procedure TH6.B; begin end;
procedure TH7.A; begin end;
procedure TH7.B; begin end;
procedure TH8.A; begin end;
procedure TH8.B; begin end;
procedure TH9.A; begin end;
procedure TH9.B; begin end;
procedure TH10.A; begin end;
procedure TH10.B; begin end;
procedure TH11.A; begin end;
procedure TH11.B; begin end;

var
  J: Integer;
begin
  J := 'a';
end.
