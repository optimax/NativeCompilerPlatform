program FieldNamesBeforeMembers;
{ A field's names that end without their colon at a method or a property, as dcc64 37.0 reads on (TO-DO-PAS "Native
  Pascal: A Field's or a Variable's Names Ending Without Their Colon as dcc64 Reads On"): procedure or function is their
  type, a procedural type, the method's name after it E2070 (left out by dcc64's rule for errors close together) and
  skipped up to the semicolon, so that the method is not declared (E2003 at its implementation); a function's name its
  result type, its colon "';' expected" and the type's name after it another field's name; a directive after the
  semicolon another field's name; property, the property's name and its colon skipped, the type's name another field's. }
{$APPTYPE CONSOLE}

type
  TA = class
    A
    procedure M;
  end;

  TB = class
    B
    procedure N; virtual;
    C: Integer;
  end;

  TC = class
    D
    function F: Integer;
  end;

  TD = class
    E
    property P: Integer;
  end;

procedure TA.M;
begin
end;

begin
  WriteLn(1);
end.
