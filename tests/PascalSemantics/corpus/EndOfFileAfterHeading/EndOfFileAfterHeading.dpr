program EndOfFileAfterHeading;
{ The end of file right after a program's heading, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): it reads the end of
  file twice more, looking for uses and a declaration, so that "Declaration expected" is three lines after
  the file's last. }
{$APPTYPE CONSOLE}
