program StrUntypedSpreadErrors;
{ Str of an untyped parameter's value or of a type parameter's whose call goes on over lines (TO-DO-PAS "Native Pascal:
  What dcc64 Reports After a Str of an Untyped Parameter Spread Over Lines"; the Language Reference's section 16, item
  250, removed), as dcc64 37.0 reads on after the value's E2008: a precision an argument too many, E2034 at its colon;
  then of a string variable E2008 at the comma before it and at it, E2014 naming its type at the token after it, a third
  argument's comma too, and nothing more in the routine; without one E2008 at the closing parenthesis; and after a call
  without a string variable, Str(X) after its E2035 too, E2008 at the token after it, the routine read on; each token on
  a line of its own (the corpus's StrUntypedLineErrors for one line or two). Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TG<T> = class
    procedure Precision(X: T);
    procedure Alone(X: T);
    procedure NoText(X: T);
  end;

var
  S: string;
  SS: ShortString;
  LongStringVariableName: string;
  I: Integer;

procedure Precision(var X);
begin
  Str(
    X
    :
    5
    :
    2
    ,
    S
    )
    ;
  I := 'a';
end;

procedure PrecisionShort(var X);
begin
  Str(
    X
    :
    5
    :
    2
    ,
    SS
    )
    ;
  I := 'a';
end;

procedure PrecisionThree(var X);
begin
  Str(
    X
    :
    5
    :
    2
    ,
    S
    ,
    S
    )
    ;
  I := 'a';
end;

procedure PrecisionNoText(var X);
begin
  Str(
    X
    :
    5
    :
    2
    )
    ;
  I := 'a';
end;

procedure Alone(var X);
begin
  Str(
    X
    )
    ;
  I := 'a';
end;

procedure AloneBeforeEnd(var X);
begin
  Str(
    X
    )
end;

procedure TG<T>.Precision(X: T);
begin
  Str(
    X
    :
    5
    :
    2
    ,
    S
    )
    ;
  I := 'a';
end;

procedure TG<T>.Alone(X: T);
begin
  Str(
    X
    )
    ;
  I := 'a';
end;

procedure TG<T>.NoText(X: T);
begin
  Str(
    X
    :
    5
    :
    2
    )
    ;
  I := 'a';
end;

begin
end.
