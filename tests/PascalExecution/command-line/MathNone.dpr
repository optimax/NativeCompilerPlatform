program MathNone;
{ A program of npas's checks of the correctly rounded math library (tests\PascalExecution\Program.cs, TO-DO-PAS "Native Pascal:
  System and System.Math on the CoreMath Library"): it uses System.Math and calls none of its transcendental functions, so it is
  built where no CoreMath.nlib is found, System.Math compiled from its source where its .nlib records the library. }
{$APPTYPE CONSOLE}
uses
  System.Math;
begin
  WriteLn(Max(1, 2), ' ', Floor(2.5), ' ', Sqrt(2.0):0:6);
end.
