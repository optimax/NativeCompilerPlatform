program InlineAbsolute;

{ An operand after an inline variable's declaration, absolute among them, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: absolute Over a Variable of Another Type or a Local"): E2066 Missing operator or semicolon. }

var
  I: Integer;
begin
  var X: Byte Foo;
  var Y := 5 Bar;
  var Z: Integer := 5 Baz;
  var V: Byte absolute I;
  var U, T: Byte absolute I;
end.
