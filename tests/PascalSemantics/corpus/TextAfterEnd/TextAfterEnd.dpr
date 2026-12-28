program TextAfterEnd;

{ W1011 for the text after a source's final end., as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: W1011 for a Comment
  After end."): a brace or a parenthesis-star comment at its end, text that is no comment at its first word, one
  warning at the first of them, of a program and a unit alike; nothing for // comments and white space, nor under
  WARNINGS OFF. }

uses
  TextAfterEndBrace, TextAfterEndWords, TextAfterEndSlash, TextAfterEndQuiet, TextAfterEndOff, TextAfterEndOpen;

begin
end.
(* Output:
*)
{ a second comment, not warned of }
