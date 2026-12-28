program EnumerationAndQualifiedTypeErrors;

{$APPTYPE CONSOLE}

// The parser reading on as dcc64 37.0 does after an enumeration's element that is no name (T2 = (5) deprecated: the
// tokens skipped to a name, deprecated an element, then "',' or ')' expected but ';' found") and after a declaration's
// type named past a name no scope declares (V: Unit1.TMissing: E2003, "';' expected but '.' found", TMissing the next
// declaration's name; E2007 for the name used again).

type
  T1 = (5);
  T2 = (5)             deprecated;
  T3 = (5)             platform;
  T4 = (5, A);
  T5 = (A, 5)          deprecated;
  T6 = (5)             deprecated 'm';
  U = Integer;

procedure P(X: Unit1.TMissing; Y: Integer);
begin
  Y := 'a';
end;

procedure Q(X: AVeryLongUnitName.TMissing; Y: Integer);
begin
  Y := 'b';
end;

procedure R(X: AnotherLongUnitName.TMissing);
begin
end;

procedure S(X: Unit3.TMissing                 ; Y: Integer);
begin
  Y := 1;
end;

type
  T = YetAnotherLongName.TMissing;
  TR = record
    F: FieldLongUnitName.TMissing;
    G: Integer;
  end;

var
  V: Unit1.TMissing;
  W: AFourthLongUnitName.TMissing;
  Z: Unit2.TMissing                     ;
  I: Integer;

begin
  I := 'c';
end.
