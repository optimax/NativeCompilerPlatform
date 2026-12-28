program HelperClassAfterField;

{$APPTYPE CONSOLE}

// A helper's field before a class method, and with an initializer, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A
// Helper's Field Before a Class Method and With an Initializer, as dcc64"): right after a field (E2599), dcc64 takes class
// away from the next method, which is then a method: no E2398 in a record helper, its implementation written with class
// E2037 (the declaration E2065), its call through the type E2076; marked static it is E2376, a class method again, which
// an implementation without class does not implement. After a visibility section or a class var section's field, class
// stays. A
// field's initializer is "'END' expected but '=' found" at its =, and at its semicolon "'END' expected" by dcc64's rule for
// errors close together, the members after it read on. dcc64's lines. Written for these checks.

type
  TRec1 = record X: Integer; end;
  TRec2 = record X: Integer; end;
  TRec3 = record X: Integer; end;
  TRec4 = record X: Integer; end;
  TRec5 = record X: Integer; end;
  TRec6 = record X: Integer; end;
  TRec7 = record X: Integer; end;
  TObj1 = class end;
  TObj2 = class end;
  TObj3 = class end;

  TH1 = record helper for TRec1
    F: Integer;
    class procedure C1;
    class procedure C2;
  end;
  TH2 = record helper for TRec2
    F: Integer;
    class procedure C3; static;
    class function C4: Integer; static;
  end;
  TH3 = record helper for TRec3
    F: Integer;
    class procedure C5; static;
  end;
  TH4 = record helper for TRec4
    procedure M;
    F, G: Integer;
    class function C6: Integer;
  end;
  TH5 = record helper for TRec5
    F: Integer;
  public
    class procedure C7;
  class var
    CV: Integer;
    class procedure C8;
  end;
  TH6 = class helper for TObj1
    F: Integer;
    class procedure C9;
  end;
  TH7 = class helper for TObj2
    F: Integer;
    class function C10: Integer;
    class function C11: Integer;
  end;
  TH8 = record helper for TRec6
    F: Integer = 5;
    procedure M;
    G, H: Integer = 6;
    I: Integer =    Missing1;
  end;
  TH9 = class helper for TObj3
    procedure M;
    F: Integer = 5;
    G: Integer;
  end;
  TH10 = record helper for TRec7
    F: Integer;
    class procedure C12;
  end;

procedure TH1.C1; begin end;
class procedure TH1.C2; begin end;
class procedure TH2.C3; begin end;
class function TH2.C4: Integer; begin Result := 0; end;
procedure TH3.C5; begin end;
procedure TH4.M; begin end;
class function TH4.C6: Integer; begin Result := 0; end;
class procedure TH5.C7; begin end;
class procedure TH5.C8; begin end;
class procedure TH6.C9; begin end;
function TH7.C10: Integer; begin Result := 0; end;
class function TH7.C11: Integer; begin Result := 0; end;
procedure TH8.M; begin end;
procedure TH9.M; begin end;
procedure TH10.C12; begin end;

begin
  WriteLn(TObj2.C11);
  WriteLn(TObj2.C10);
end.
