program SystemPointerNames;
{ PObject and PFileRec, which dcc64 37.0's System does not declare (TO-DO-PAS "Native Pascal: System's PObject and
  PFileRec Beside dcc64's System"): undeclared without System.Generics.Collections, which declares PObject (E2003),
  and System.PObject and System.PFileRec undeclared too; System's TFileRec and TTextRec are. On dcc64's lines and
  messages. }

{$APPTYPE CONSOLE}

var
  F: TFileRec;
  T: TTextRec;
  P: PFileRec;
  Q: PObject;
  R: System.PObject;
  S: System.PFileRec;

begin
  F.Mode := 0;
  T.Mode := 0;
end.
