unit DirectivesAfterEndSpan;

{ A conditional opened before the final end. and closed after it, its ELSE there: W1011 at the ELSE's end. }

interface

const
  SpanValue = 1;

implementation

{$IFDEF MSWINDOWS}
end.
{$ELSE}
not read
{$ENDIF}
