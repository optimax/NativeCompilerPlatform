unit ConditionsAfterEndUnit;

{ After its final end., $IF directives' expressions of its interface's types and its implementation's constants.
  Written for these checks. }

interface

type
  TFoo = record
    A, B: Integer;
  end;

procedure Waiting;

implementation

const
  KI = 5;

initialization
end.
{$IF SizeOf(TFoo) = 8}{$ENDIF}
{$IF KI}{$ENDIF}
{$IF KI = 5}{$ENDIF}
{$IF Foo + 1 = 1}{$ENDIF}
{$IFDEF X}{$ELSEIF 'b'}{$ENDIF}
