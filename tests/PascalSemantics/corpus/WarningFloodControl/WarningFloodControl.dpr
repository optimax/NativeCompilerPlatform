program WarningFloodControl;

{ dcc64 37.0's flood control over warnings (TO-DO-PAS "Native Pascal: W1012 Flood Control After an Error"): before any
  error every warning is given; once an error has been reported anywhere before, in another routine too, a warning on
  the line of the last warning given, at most 10 columns after it where dcc64's reading is (the token after a case
  label's bound, an argument, an assigned value or a comparison's right operand), is left out, whatever its code, and
  an error between starts the count anew, as a warning does for errors. Each on dcc64's line. Written for these
  checks. }

{$APPTYPE CONSOLE}

const
  KA: Byte = 300; KB: Byte = 400;

var
  B: Byte;
  I: Integer;

procedure Three(X: Byte; Y: Byte; Z: Byte);
begin
end;

procedure Before;
begin
  case B of 300..400: ; end;
  Three(300, 400, 500);
  B := 300; B := 400;
  if (B<0)or(B<0) then ;
end;

procedure Early;
begin
  I := 'a';
end;

procedure Later;
begin
  case B of 300..400: ; end;
end;

const
  KC: Byte = 300; KD: Byte = 400;

var
  VA: Byte = 300; VB: Byte = 400;

begin
  case B of 300..400: ; end;
  case B of 300.. 400: ; end;
  case B of 300 ..     400: ; end;
  case B of 300 ..      400: ; end;
  case B of 300,400: ; end;
  case B of 300, 500, 600, 700: ; end;
  Three(300, 400, 500);
  Three(300,       400, 1);
  B := 300; B := 400;
  B := 300;  B := 400;
  if (B<0)or(B<0) then ;
  if (B < 0) or (B < 0) then ;
  if (B<0)or(B>255) then ;
  case B of 300: if B<0 then ; end;
  Three(300, 'a', 400);
  Three(300, 400, 'a');
  Three('a', 300, 400);
  Three('a', 'b', 300);
  Three(300, 'a', 'b');
  Three(300, B, 400);
end.
