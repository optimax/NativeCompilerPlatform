program AnsiPointerNarrowedConstants;

{ A wide character or string constant given to a PAnsiChar, W1062 where the ANSI code page has no character of one of its
  characters, at the constant's statement or declaration, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: #$80 Given to a
  PAnsiChar as dcc64's Byte", its probes): as an argument, assigned, and as a typed constant's value; #$20AC, the code page's
  euro sign, is no loss. The program writes 63, 97, 97, 65, 63 and 128 in dcc64 37.0 under code page 1252. Written for these
  checks. }

{$APPTYPE CONSOLE}

procedure ShowA(PA: PAnsiChar);
begin
  WriteLn(Ord(PA^));
end;

const
  CA: PAnsiChar = #$0080;

var
  PA: PAnsiChar;
begin
  ShowA(#$0080);
  ShowA('a'#$0100);
  PA := 'a'#$0100;
  ShowA(PA);
  PA := #$0100;
  ShowA(PA);
  ShowA(CA);
  ShowA(#$20AC);
end.
