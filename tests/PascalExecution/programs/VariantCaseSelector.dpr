program VariantCaseSelector;

{ A case statement's selector that is a Variant, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Variant Case
  Selector"): evaluated once and converted as a variant given to an Integer, its labels Integer constants. A string is
  read as a number ('2', ' 3 '), a real and a Currency rounded to even (0.5 0, 1.5 and 2.5 2, 3.5 4, -1.5 and -2.5 -2),
  True -1, False and Unassigned 0; Null and a string that is no number raise EVariantTypeCastError, a value beyond an
  Integer EVariantOverflowError. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

var
  Calls: Integer;

procedure Ints(const V: Variant);
begin
  try
    case V of
      1: Writeln('one');
      2, 3: Writeln('two or three');
      10..20: Writeln('ten to twenty');
      -5: Writeln('minus five');
      -1: Writeln('minus one');
      0: Writeln('zero');
      4: Writeln('four');
      -2: Writeln('minus two');
    else
      Writeln('else');
    end;
  except
    on E: Exception do Writeln(E.ClassName, ': ', E.Message);
  end;
end;

function Next: Variant;
begin
  Inc(Calls);
  Result := Calls;
end;

var
  V: Variant;
  C: Currency;
  B: Byte;
begin
  Ints(1);
  Ints(3);
  Ints(15);
  Ints(-5);
  Ints(7);
  Ints('2');
  Ints(' 3 ');
  Ints(0.5);
  Ints(1.5);
  Ints(2.5);
  Ints(3.5);
  Ints(-1.5);
  Ints(-2.5);
  Ints(Int64(12));
  Ints(True);
  Ints(False);
  Ints(Unassigned);
  C := 3.5;
  Ints(C);
  B := 4;
  Ints(B);
  Ints(Null);
  Ints('x');
  Ints(1e10);
  Ints(Int64(5000000000));
  V := 300;
  case V of
    300: Writeln('300');
  end;
  case Next of
    1: Writeln('next one');
    2: Writeln('next two');
  end;
  Writeln(Calls);
  V := 2;
  case V + 1 of
    3: Writeln('three');
  else
    Writeln('not three');
  end;
end.

(* Output:
one
two or three
ten to twenty
minus five
else
two or three
two or three
zero
two or three
two or three
four
minus two
minus two
ten to twenty
minus one
zero
zero
four
four
EVariantTypeCastError: Could not convert variant of type (Null) into type (Integer)
EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
EVariantOverflowError: Overflow while converting variant of type (Double) into type (Integer)
EVariantOverflowError: Overflow while converting variant of type (Int64) into type (Integer)
300
next one
1
three
*)
