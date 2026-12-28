program ConditionsAfterEnd;

{ The $IF and $ELSEIF directives' expressions after a source's final end., evaluated as dcc64 37.0 evaluates them
  there (TO-DO-PAS "Native Pascal: Directives After the Final end. That Need the Binder"): in the scope of the program's end, of its
  constants, types and the System functions; a name no scope declares is a value in error that nothing reports, a
  variable's value one that is no constant; E2012 for a value that is no Boolean, E2029 for a type named without a
  typecast's '(', the expression's own errors, each at its directive, in a region left out too, before the E2065 at the
  program's end. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TFoo = record
    A, B: Integer;
  end;
  TE = (eA, eB, eC);

const
  K = 3;
  B8: Byte = 3;

var
  V: Integer;

function F: Boolean;
begin
  Result := True;
end;

procedure P;
begin
end;

procedure Waiting; forward;

begin
  ReadLn(V);
  WriteLn(V);
end.
{$IF 'a'}{$ENDIF}
{$IF Foo}{$ENDIF}
{$IF Foo = 0}{$ENDIF}
{$IF Foo + 'a' = 2}{$ENDIF}
{$IF Foo.Bar}{$ENDIF}
{$IF not Foo}{$ENDIF}
{$IF Foo(1) = 0}{$ENDIF}
{$IF High(Byte) = 255}{$ENDIF}
{$IF Length('abc') = 3}{$ENDIF}
{$IF Ord('A') = 65}{$ENDIF}
{$IF Chr(65) = 'A'}{$ENDIF}
{$IF Abs(-3) = K}{$ENDIF}
{$IF SizeOf(TFoo) = 8}{$ENDIF}
{$IF Ord(High(TE)) = 2}{$ENDIF}
{$IF TE(1) = eB}{$ENDIF}
{$IF TFoo = 0}{$ENDIF}
{$IF TFoo}{$ENDIF}
{$IF Integer}{$ENDIF}
{$IF 1 div 0 = 0}{$ENDIF}
{$IF 1 + 'a' = 2}{$ENDIF}
{$IF K}{$ENDIF}
{$IF V}{$ENDIF}
{$IF V = 0}{$ENDIF}
{$IF B8 > 300}{$ENDIF}
{$IF F}{$ENDIF}
{$IF P}{$ENDIF}
{$IF F = 1}{$ENDIF}
{$IFDEF NOPE}{$IF 'b'}{$ENDIF}{$ENDIF}
{$IFDEF NOPE}{$ELSEIF K}{$ENDIF}
