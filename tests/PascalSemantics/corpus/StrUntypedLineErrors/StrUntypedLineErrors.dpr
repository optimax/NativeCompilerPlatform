program StrUntypedLineErrors;
{ Str of an untyped parameter's value with a width, with a precision on one line or over two (TO-DO-PAS "Native Pascal:
  What dcc64 Reports After a Str of an Untyped Parameter Spread Over Lines"; the Language Reference's section 16, item
  250, removed; the corpus's StrUntypedSpreadErrors for each token on a line of its own), as dcc64 37.0 reads on after
  the value's E2008: Str(X:5) E2035 then E2008 at the token after the call; with a precision and a string variable on
  one line its flood control leaves out the errors within 10 columns of the one before, so that a long variable's name
  or a wide width shows the E2014 at the token after the variable, a third argument's comma too, nothing more in the
  routine; Str(X:5:2) its E2008 at the closing parenthesis on the next line, the routine read on. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  S: string;
  LongStringVariableName: string;
  I: Integer;

procedure Width(var X);
begin
  Str(
    X
    :
    5
    )
    ;
  I := 'a';
end;

procedure OneLine(var X);
begin
  Str(X:5:2, S);
  I := 'a';
end;

procedure OneLineLong(var X);
begin
  Str(X:5:2, LongStringVariableName);
  I := 'a';
end;

procedure OneLineThree(var X);
begin
  Str(X:5:2, LongStringVariableName, S);
  I := 'a';
end;

procedure WideWidth(var X);
begin
  Str(X:12345:2, S);
  I := 'a';
end;

procedure TextOnNextLine(var X);
begin
  Str(X:5:2,
    S);
  I := 'a';
end;

procedure CloseOnNextLine(var X);
begin
  Str(X:5:2, LongStringVariableName
    );
  I := 'a';
end;

procedure PrecisionCloseOnNextLine(var X);
begin
  Str(X:5:2
    );
  I := 'a';
end;

procedure AloneOnOneLine(var X);
begin
  Str(X);
  I := 'a';
end;

begin
end.
