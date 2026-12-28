program UnknownDirectives;

{ Compiler directives dcc64 37.0 knows none of, as it reports them (TO-DO-PAS "Native Pascal: E1030 for a Compiler
  Directive npas Does Not Know, as dcc64"): E1030 naming each as written, Free Pascal's among them, and an item of a list
  of switches, or a switch's setting after a name, that names none; nothing for directives it knows that npas leaves
  alone, nor for any directive in source left out by a conditional (Free Pascal's mode under $IFDEF FPC). }

{$APPTYPE CONSOLE}
{$mode objfpc}
{$GOTO ON}
{$MACRO ON}
{$PACKRECORDS C}
{$CODEPAGE UTF8}
{$FOO}
{$foo bar}
{$Foo2 'x'}
{$H+,FOO}
{$FOO+}
{$MODESWITCH ADVANCEDRECORDS}
{$IFDEF FPC}
{$mode delphi}
{$MODESWITCH ADVANCEDRECORDS}
{$ENDIF}
{$IF Defined(FPC)}
{$PACKRECORDS C}
{$ELSE}
{$IMAGEBASE $400000}
{$ENDIF}
{$REGION 'Known'}
{$HPPEMIT '// x'}
{$ENDREGION}
{$SETPEFLAGS 1}
{$WEAKLINKRTTI ON}
{$K foo}
{$H+,J-}
{$ScopedEnums Off}

var
  I: Integer;

begin
  I := 1;
  Writeln(I);
end.
