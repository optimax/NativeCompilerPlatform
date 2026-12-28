program MathSin;
{ A program of npas's checks of the correctly rounded math library (tests\PascalExecution\Program.cs, TO-DO-PAS "Native Pascal:
  System and System.Math on the CoreMath Library"): its Sin is a call of CoreMath.nlib's cr_sin, which its HNIR listing shows,
  and where no CoreMath.nlib is found it is refused, at Sin, naming the library. }
{$APPTYPE CONSOLE}
begin
  WriteLn(Sin(0.5):0:12);
end.
