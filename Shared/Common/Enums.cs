namespace IPMS.Core;

public enum UserRole { Policyholder, InsuranceOfficer, Administrator }
public enum PolicyStatus { Active, Lapsed, Cancelled, Matured, Surrendered }
public enum ClaimStatus { Submitted, UnderReview, Approved, Rejected, Settled, Closed }
public enum ProductLine { Life, Health, Motor, Property, Travel }
public enum PaymentMode { NetBanking, UPI, Card, NEFT }
public enum RefundStatus { Initiated, Processed, Failed }
public enum ExportFormat { Txt, Pdf }