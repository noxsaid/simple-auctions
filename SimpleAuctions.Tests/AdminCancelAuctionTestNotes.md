# Users are non-admin by default. Only an admin can cancel. Cancellation keeps the auction and bids for history, marks it cancelled, and gives it no winner.”



Admin is logged in and tries to cancel an auction → allowed; auction is marked cancelled.
Normal user is logged in and tries to cancel → denied; auction stays unchanged.
Nobody is logged in and tries to cancel → denied; auction stays unchanged.

 
 