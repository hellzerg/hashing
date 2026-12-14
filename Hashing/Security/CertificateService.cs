using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace Hashing
{
    internal enum CertificatePurpose
    {
        TlsServer,
        TlsClient,
        CodeSigning,
        TlsServerAndClient,
        GeneralPurpose
    }

    internal sealed class CertificateGenerationOptions
    {
        internal string CommonName;
        internal string[] SubjectAlternativeNames;
        internal CertificatePurpose Purpose;
        internal int KeySize;
        internal int ValidityDays;
    }

    internal enum CertificateChainElementRole
    {
        Leaf,
        Intermediate,
        Root,
        LeafRoot
    }

    internal sealed class CertificateChainElement
    {
        internal CertificateChainElementRole Role;
        internal CertificateInspectionResult Details;
        internal CertificateInspectionResult OwnerResult;
    }

    internal enum CertificateDiagnosticSeverity
    {
        Information,
        Warning,
        Critical
    }

    internal sealed class CertificateDiagnostic
    {
        internal CertificateDiagnosticSeverity Severity;
        internal string Message;
    }

    internal enum CertificateRevocationStatus
    {
        NotChecked,
        Good,
        Revoked,
        Unavailable,
        Error
    }

    internal sealed class CertificateInspectionResult
    {
        internal string SourcePath;
        internal string Subject;
        internal string Issuer;
        internal string SerialNumber;
        internal string Thumbprint;
        internal string NotBefore;
        internal string NotAfter;
        internal DateTime ValidFromDate;
        internal DateTime ValidToDate;
        internal string SignatureAlgorithm;
        internal string SignatureAlgorithmOid;
        internal string PublicKey;
        internal string PublicKeyAlgorithmOid;
        internal int PublicKeySize;
        internal bool IsCertificateAuthority;
        internal bool HasKeyUsageExtension;
        internal bool KeyCertSignAllowed;
        internal bool HasServerAuthenticationEku;
        internal IList<CertificateDiagnostic> Diagnostics = new List<CertificateDiagnostic>();
        internal string KeyUsage;
        internal string EnhancedKeyUsage;
        internal string SubjectAlternativeNames;
        internal string CertificatePolicies;
        internal string AuthorityInformationAccess;
        internal string CrlDistributionPoints;
        internal string Sha256Fingerprint;
        internal byte[] EncodedCertificate;
        internal string BasicConstraints;
        internal string ChainStatus;
        internal string ChainElementStatus;
        internal string RevocationStatusDetail;
        internal CertificateRevocationStatus RevocationStatus;
        internal IList<CertificateChainElement> ChainElements = new List<CertificateChainElement>();
        internal bool ChainTrustKnown;
        internal bool ChainTrusted;
        internal bool HasPrivateKey;
        internal bool IsTimeValid;
        internal string Error;

        internal string GetDetails()
        {
            string notSpecified = ToolText.Get("certificateDetailsNotSpecified", "Not specified");
            if (!string.IsNullOrWhiteSpace(Error))
                return ToolText.Get("certificateDetailsFile", "File") + ": " + SourcePath + Environment.NewLine +
                    ToolText.Get("authenticodeDetailError", "Error") + ": " + Error;

            StringBuilder text = new StringBuilder();
            text.AppendLine(ToolText.Get("certificateDetailsFile", "File") + ": " + SourcePath);
            text.AppendLine(ToolText.Get("certificateDetailsSubject", "Subject") + ": " + Subject);
            text.AppendLine(ToolText.Get("certificateDetailsIssuer", "Issuer") + ": " + Issuer);
            text.AppendLine(ToolText.Get("certificateDetailsSerial", "Serial number") + ": " + SerialNumber);
            text.AppendLine(ToolText.Get("certificateDetailsThumbprint", "Thumbprint (SHA-1)") + ": " + Thumbprint);
            text.AppendLine(ToolText.Get("certificateDetailsSha256Fingerprint", "SHA-256 fingerprint") + ": " + (Sha256Fingerprint ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsValidFrom", "Valid from") + ": " + NotBefore);
            text.AppendLine(ToolText.Get("certificateDetailsValidTo", "Valid to") + ": " + NotAfter);
            text.AppendLine(ToolText.Get("certificateDetailsTimeValidity", "Time validity") + ": " +
                ToolText.Get(IsTimeValid ? "certificateDetailsValid" : "certificateDetailsExpired", IsTimeValid ? "Valid" : "Expired or not yet valid"));
            text.AppendLine(ToolText.Get("certificateDetailsSignatureAlgorithm", "Signature algorithm") + ": " + SignatureAlgorithm);
            text.AppendLine(ToolText.Get("certificateDetailsPublicKey", "Public key") + ": " + PublicKey);
            text.AppendLine(ToolText.Get("certificateDetailsKeyUsage", "Key usage") + ": " + (KeyUsage ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsEnhancedKeyUsage", "Enhanced key usage") + ": " + (EnhancedKeyUsage ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsSan", "Subject alternative names") + ": " + (SubjectAlternativeNames ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsCertificatePolicies", "Certificate policies") + ": " + (CertificatePolicies ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsBasicConstraints", "Basic constraints") + ": " + (BasicConstraints ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsPrivateKey", "Private key included") + ": " +
                ToolText.Get(HasPrivateKey ? "certificateDetailsYes" : "certificateDetailsNo", HasPrivateKey ? "Yes" : "No"));
            text.AppendLine(ToolText.Get("certificateDetailsTrustStatus", "Chain trust") + ": " + GetTrustStatusText());
            if (!string.IsNullOrWhiteSpace(ChainElementStatus))
                text.AppendLine(ToolText.Get("certificateChainElementStatus", "Certificate status") + ": " + ChainElementStatus);
            if (!string.IsNullOrWhiteSpace(ChainStatus))
                text.AppendLine(ToolText.Get("certificateDetailsChain", "Chain status") + ": " + ChainStatus);
            text.AppendLine(ToolText.Get("certificateDetailsRevocationStatus", "Revocation status") + ": " + GetRevocationStatusText());
            text.AppendLine(ToolText.Get("certificateDetailsRevocation", "Revocation details") + ": " +
                (RevocationStatusDetail ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateRevocationMethod", "Online revocation checks use Windows and the certificate-provided OCSP/CRL endpoints where available."));
            text.AppendLine(ToolText.Get("certificateDetailsAuthorityInfo", "Authority information access (OCSP / CA issuer URLs)") + ": " +
                (AuthorityInformationAccess ?? notSpecified));
            text.AppendLine(ToolText.Get("certificateDetailsCrlDistributionPoints", "CRL distribution points") + ": " +
                (CrlDistributionPoints ?? notSpecified));
            text.AppendLine();
            text.AppendLine(ToolText.Get("certificateSecurityDiagnostics", "Security diagnostics"));
            if (Diagnostics == null || Diagnostics.Count == 0)
            {
                text.Append(ToolText.Get("certificateDiagnosticNoIssues", "No common certificate security issues were detected."));
            }
            else
            {
                foreach (CertificateDiagnostic diagnostic in Diagnostics)
                {
                    string severity = diagnostic.Severity == CertificateDiagnosticSeverity.Critical
                        ? ToolText.Get("certificateDiagnosticCritical", "Critical")
                        : diagnostic.Severity == CertificateDiagnosticSeverity.Warning
                            ? ToolText.Get("certificateDiagnosticWarning", "Warning")
                            : ToolText.Get("certificateDiagnosticInformation", "Information");
                    text.AppendLine("[" + severity + "] " + diagnostic.Message);
                }
            }
            return text.ToString().TrimEnd('\r', '\n');
        }

        internal string GetTrustStatusText()
        {
            if (!ChainTrustKnown)
                return ToolText.Get("certificateTrustUnknown", "Unknown");
            return ToolText.Get(ChainTrusted ? "certificateTrustTrusted" : "certificateTrustUntrusted",
                ChainTrusted ? "Trusted by Windows" : "Untrusted");
        }

        internal string GetRevocationStatusText()
        {
            switch (RevocationStatus)
            {
                case CertificateRevocationStatus.Good:
                    return ToolText.Get("certificateRevocationGood", "No revocation was reported by the Windows chain engine.");
                case CertificateRevocationStatus.Revoked:
                    return ToolText.Get("certificateRevocationRevoked", "Revoked");
                case CertificateRevocationStatus.Unavailable:
                    return ToolText.Get("certificateRevocationUnavailable", "Could not determine revocation status (offline or unavailable endpoint).");
                case CertificateRevocationStatus.Error:
                    return ToolText.Get("certificateRevocationError", "Revocation check failed");
                default:
                    return ToolText.Get("certificateRevocationNotChecked", "Not checked (root certificates are excluded).");
            }
        }
    }

    internal static class CertificateService
    {
        private sealed class RevocationElementAssessment
        {
            internal CertificateRevocationStatus Status;
            internal string Detail;
        }

        private sealed class RevocationAssessment
        {
            internal CertificateRevocationStatus OverallStatus = CertificateRevocationStatus.Error;
            internal string OverallDetail;
            internal readonly Dictionary<string, RevocationElementAssessment> Elements =
                new Dictionary<string, RevocationElementAssessment>(StringComparer.OrdinalIgnoreCase);
        }

        internal const int MaximumValidityDays = 7305;

        private const string ServerAuthenticationOid = "1.3.6.1.5.5.7.3.1";
        private const string AnyExtendedKeyUsageOid = "2.5.29.37.0";
        private const string ClientAuthenticationOid = "1.3.6.1.5.5.7.3.2";
        private const string CodeSigningOid = "1.3.6.1.5.5.7.3.3";
        private static readonly Regex PemCertificate = new Regex(
            "-----BEGIN CERTIFICATE-----\\s*(?<data>[A-Za-z0-9+/\\r\\n=]+)\\s*-----END CERTIFICATE-----",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        internal static X509Certificate2 CreateSelfSigned(CertificateGenerationOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(options.CommonName))
                throw new ArgumentException("A common name is required.", nameof(options));
            if (options.KeySize != 2048 && options.KeySize != 3072 && options.KeySize != 4096)
                throw new ArgumentOutOfRangeException(nameof(options.KeySize));
            if (options.ValidityDays < 1 || options.ValidityDays > MaximumValidityDays)
                throw new ArgumentOutOfRangeException(nameof(options.ValidityDays));

            using (RSA rsa = RSA.Create())
            {
                rsa.KeySize = options.KeySize;
                X500DistinguishedName subject = new X500DistinguishedName("CN=" + EscapeDistinguishedName(options.CommonName.Trim()));
                CertificateRequest request = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

                request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(GetKeyUsage(options.Purpose), true));
                request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
                AddEnhancedKeyUsage(request, options.Purpose);
                AddSubjectAlternativeNames(request, options.SubjectAlternativeNames, options.CommonName, options.Purpose);

                DateTimeOffset notBefore = DateTimeOffset.UtcNow.AddMinutes(-5);
                DateTimeOffset notAfter = DateTimeOffset.UtcNow.AddDays(options.ValidityDays);
                return request.CreateSelfSigned(notBefore, notAfter);
            }
        }

        internal static List<CertificateInspectionResult> InspectFiles(IEnumerable<string> filePaths, string password)
        {
            List<CertificateInspectionResult> results = new List<CertificateInspectionResult>();
            foreach (string path in filePaths ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                List<X509Certificate2> certificates = null;
                try
                {
                    certificates = LoadCertificates(path, password);
                    if (certificates.Count == 0)
                    {
                        results.Add(new CertificateInspectionResult { SourcePath = path, Error = "No certificates were found in the selected file." });
                        continue;
                    }

                    foreach (X509Certificate2 certificate in certificates)
                        results.Add(InspectCertificate(path, certificate, certificates));
                }
                catch (Exception ex)
                {
                    results.Add(new CertificateInspectionResult { SourcePath = path, Error = ex.Message });
                }
                finally
                {
                    if (certificates != null)
                    {
                        foreach (X509Certificate2 certificate in certificates)
                            certificate.Dispose();
                    }
                }
            }
            return results;
        }

        internal static bool TryValidatePfxPassword(string path, string password, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = ToolText.Get("certificatePasswordReadError", "No PFX/P12 file was specified.");
                return false;
            }

            X509Certificate2Collection certificates = new X509Certificate2Collection();
            try
            {
                certificates.Import(path, password, X509KeyStorageFlags.EphemeralKeySet);
                if (certificates.Count == 0)
                {
                    error = ToolText.Get("certificatePasswordNoCertificates", "The selected PFX/P12 file does not contain any certificates.")
                        + Environment.NewLine + Path.GetFileName(path);
                    return false;
                }

                return true;
            }
            catch (CryptographicException)
            {
                error = ToolText.Get(
                    "certificatePasswordInvalid",
                    "The password is incorrect, or this PFX/P12 file cannot be opened. Please try again.")
                    + Environment.NewLine + Path.GetFileName(path);
                return false;
            }
            catch (Exception ex)
            {
                error = ToolText.Get("certificatePasswordReadError", "Could not read the selected PFX/P12 file: ")
                    + ex.Message + Environment.NewLine + Path.GetFileName(path);
                return false;
            }
            finally
            {
                foreach (X509Certificate2 certificate in certificates)
                    certificate.Dispose();
            }
        }

        internal static void ExportPfxAndCer(X509Certificate2 certificate, string pfxPath, string password)
        {
            if (certificate == null) throw new ArgumentNullException(nameof(certificate));
            if (!certificate.HasPrivateKey)
                throw new InvalidOperationException("The generated certificate does not contain a private key.");
            if (string.IsNullOrEmpty(password) || password.Length < 12)
                throw new ArgumentException("Use a password containing at least 12 characters.", nameof(password));

            string fullPfxPath = Path.GetFullPath(pfxPath);
            string cerPath = Path.ChangeExtension(fullPfxPath, ".cer");
            byte[] pfxBytes = certificate.Export(X509ContentType.Pfx, password);
            byte[] cerBytes = certificate.Export(X509ContentType.Cert);

            string pfxTemporary = WriteTemporary(fullPfxPath, pfxBytes);
            string cerTemporary = null;
            try
            {
                cerTemporary = WriteTemporary(cerPath, cerBytes);
                ReplaceFile(cerTemporary, cerPath);
                cerTemporary = null;
                ReplaceFile(pfxTemporary, fullPfxPath);
                pfxTemporary = null;
            }
            finally
            {
                TryDelete(pfxTemporary);
                TryDelete(cerTemporary);
            }
        }

        private static List<X509Certificate2> LoadCertificates(string path, string password)
        {
            if (ContainsPemCertificate(path))
                return LoadPemCertificates(path);

            X509Certificate2Collection collection = new X509Certificate2Collection();
            try
            {
                collection.Import(path, password, X509KeyStorageFlags.EphemeralKeySet);
                return collection.Cast<X509Certificate2>().ToList();
            }
            catch
            {
                foreach (X509Certificate2 certificate in collection)
                    certificate.Dispose();
                throw;
            }
        }

        private static bool ContainsPemCertificate(string path)
        {
            using (StreamReader reader = new StreamReader(path, Encoding.ASCII, true))
            {
                char[] header = new char[4096];
                int read = reader.Read(header, 0, header.Length);
                return read > 0 && new string(header, 0, read).IndexOf("-----BEGIN CERTIFICATE-----", StringComparison.Ordinal) >= 0;
            }
        }

        private static List<X509Certificate2> LoadPemCertificates(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            if (text.IndexOf("PRIVATE KEY-----", StringComparison.Ordinal) >= 0)
                throw new NotSupportedException(ToolText.Get(
                    "certificatePemPrivateKeyUnsupported",
                    "PEM private keys are not imported. Use a password-protected PFX/P12 file to inspect a certificate with its private key."));

            MatchCollection matches = PemCertificate.Matches(text);
            List<X509Certificate2> certificates = new List<X509Certificate2>(matches.Count);
            try
            {
                foreach (Match match in matches)
                {
                    byte[] raw = Convert.FromBase64String(Regex.Replace(match.Groups["data"].Value, @"\s+", string.Empty));
                    certificates.Add(new X509Certificate2(raw));
                }
                return certificates;
            }
            catch
            {
                foreach (X509Certificate2 certificate in certificates)
                    certificate.Dispose();
                throw;
            }
        }

        private static CertificateInspectionResult InspectCertificate(
            string sourcePath,
            X509Certificate2 certificate,
            IList<X509Certificate2> relatedCertificates)
        {
            CertificateInspectionResult result = CreateCertificateDetails(sourcePath, certificate);
            RevocationAssessment revocation = CheckRevocation(certificate, relatedCertificates);
            result.RevocationStatus = revocation.OverallStatus;
            result.RevocationStatusDetail = revocation.OverallDetail;

            using (X509Chain chain = new X509Chain())
            {
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
                AddExtraCertificates(chain.ChainPolicy, certificate, relatedCertificates);

                try
                {
                    result.ChainTrusted = chain.Build(certificate);
                    result.ChainTrustKnown = true;
                    result.ChainStatus = result.ChainTrusted
                        ? ToolText.Get("certificateDetailsChainBuilt", "Chain build succeeded; trusted by Windows.")
                        : FormatChainStatus(chain.ChainStatus, ToolText.Get("certificateDetailsChainFailed", "The certificate chain could not be validated."));
                }
                catch (Exception ex)
                {
                    result.ChainTrustKnown = false;
                    result.ChainTrusted = false;
                    result.ChainStatus = ToolText.Get("certificateDetailsChainFailed", "The certificate chain could not be validated.") + " " + ex.Message;
                }

                try
                {
                    int count = chain.ChainElements.Count;
                    for (int i = 0; i < count; i++)
                    {
                        X509ChainElement chainElement = chain.ChainElements[i];
                        X509Certificate2 chainCertificate = chainElement.Certificate;
                        CertificateChainElementRole role = GetChainElementRole(chainCertificate, i, count, result.ChainTrusted);
                        CertificateInspectionResult details = CreateCertificateDetails(sourcePath, chainCertificate);
                        details.ChainElementStatus = GetChainElementStatus(chainElement);
                        details.ChainStatus = result.ChainStatus;
                        details.ChainTrustKnown = result.ChainTrustKnown;
                        details.ChainTrusted = result.ChainTrusted;
                        RevocationElementAssessment elementRevocation;
                        if (revocation.Elements.TryGetValue(chainCertificate.Thumbprint ?? string.Empty, out elementRevocation))
                        {
                            details.RevocationStatus = elementRevocation.Status;
                            details.RevocationStatusDetail = elementRevocation.Detail;
                        }
                        else
                        {
                            bool isRootRole = role == CertificateChainElementRole.Root || role == CertificateChainElementRole.LeafRoot;
                            details.RevocationStatus = isRootRole
                                ? CertificateRevocationStatus.NotChecked
                                : revocation.OverallStatus == CertificateRevocationStatus.Error
                                    ? CertificateRevocationStatus.Error
                                    : CertificateRevocationStatus.Unavailable;
                            details.RevocationStatusDetail = isRootRole
                                ? ToolText.Get("certificateRevocationRootExcluded", "Root certificates are excluded from online revocation checks.")
                                : revocation.OverallStatus == CertificateRevocationStatus.Error
                                    ? revocation.OverallDetail
                                    : ToolText.Get("certificateRevocationUnavailableDetail", "Windows could not obtain a revocation result for this chain element.");
                        }

                        PopulateSecurityDiagnostics(details, role);
                        result.ChainElements.Add(new CertificateChainElement
                        {
                            Role = role,
                            Details = details,
                            OwnerResult = result
                        });
                    }
                }
                catch (Exception ex)
                {
                    if (result.ChainElements.Count == 0)
                        result.ChainStatus = (result.ChainStatus ?? ToolText.Get("certificateDetailsChainFailed", "The certificate chain could not be validated.")) + " " + ex.Message;
                }
            }

            // X509Chain can fail before populating ChainElements. Keep the inspected
            // certificate visible so the user can still inspect its leaf details.
            if (result.ChainElements.Count == 0)
            {
                CertificateInspectionResult leafDetails = CreateCertificateDetails(sourcePath, certificate);
                leafDetails.ChainElementStatus = result.ChainStatus;
                leafDetails.ChainStatus = result.ChainStatus;
                leafDetails.ChainTrustKnown = result.ChainTrustKnown;
                leafDetails.ChainTrusted = result.ChainTrusted;
                leafDetails.RevocationStatus = result.RevocationStatus;
                leafDetails.RevocationStatusDetail = result.RevocationStatusDetail;
                PopulateSecurityDiagnostics(leafDetails, CertificateChainElementRole.Leaf);
                result.ChainElements.Add(new CertificateChainElement
                {
                    Role = CertificateChainElementRole.Leaf,
                    Details = leafDetails,
                    OwnerResult = result
                });
            }

            PopulateSecurityDiagnostics(result, CertificateChainElementRole.Leaf);
            return result;
        }

        private static CertificateInspectionResult CreateCertificateDetails(string sourcePath, X509Certificate2 certificate)
        {
            DateTime now = DateTime.Now;
            X509BasicConstraintsExtension basicConstraints = certificate.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault();
            X509KeyUsageExtension keyUsage = certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
            X509EnhancedKeyUsageExtension enhancedUsage = certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().FirstOrDefault();
            X509Extension san = FindExtension(certificate, "2.5.29.17");
            byte[] encodedCertificate = certificate.RawData;

            string publicKey = certificate.PublicKey.Oid.FriendlyName ?? certificate.PublicKey.Oid.Value;
            int publicKeySize = 0;
            try
            {
                using (AsymmetricAlgorithm key = certificate.PublicKey.Key)
                {
                    if (key != null)
                    {
                        publicKeySize = key.KeySize;
                        publicKey += " (" + key.KeySize.ToString(CultureInfo.InvariantCulture) + " bit)";
                    }
                }
            }
            catch { }

            bool hasServerAuthenticationEku = enhancedUsage != null &&
                enhancedUsage.EnhancedKeyUsages.Cast<Oid>().Any(oid =>
                    string.Equals(oid.Value, ServerAuthenticationOid, StringComparison.Ordinal) ||
                    string.Equals(oid.Value, AnyExtendedKeyUsageOid, StringComparison.Ordinal));
            DateTime validFrom = certificate.NotBefore.ToLocalTime();
            DateTime validTo = certificate.NotAfter.ToLocalTime();

            return new CertificateInspectionResult
            {
                SourcePath = sourcePath,
                Subject = certificate.Subject,
                Issuer = certificate.Issuer,
                SerialNumber = certificate.SerialNumber,
                Thumbprint = certificate.Thumbprint,
                Sha256Fingerprint = ComputeSha256Fingerprint(encodedCertificate),
                EncodedCertificate = encodedCertificate,
                NotBefore = validFrom.ToString("G", CultureInfo.CurrentCulture),
                NotAfter = validTo.ToString("G", CultureInfo.CurrentCulture),
                ValidFromDate = validFrom,
                ValidToDate = validTo,
                IsTimeValid = now >= validFrom && now <= validTo,
                SignatureAlgorithm = (certificate.SignatureAlgorithm.FriendlyName ?? certificate.SignatureAlgorithm.Value) + " (" + certificate.SignatureAlgorithm.Value + ")",
                SignatureAlgorithmOid = certificate.SignatureAlgorithm.Value,
                PublicKey = publicKey,
                PublicKeyAlgorithmOid = certificate.PublicKey.Oid.Value,
                PublicKeySize = publicKeySize,
                IsCertificateAuthority = basicConstraints != null && basicConstraints.CertificateAuthority,
                HasKeyUsageExtension = keyUsage != null,
                KeyCertSignAllowed = keyUsage != null && (keyUsage.KeyUsages & X509KeyUsageFlags.KeyCertSign) != 0,
                HasServerAuthenticationEku = hasServerAuthenticationEku,
                KeyUsage = keyUsage == null ? null : keyUsage.Format(false),
                EnhancedKeyUsage = enhancedUsage == null
                    ? null
                    : string.Join(", ", enhancedUsage.EnhancedKeyUsages.Cast<Oid>().Select(oid => (oid.FriendlyName ?? oid.Value) + " [" + oid.Value + "]")),
                SubjectAlternativeNames = san == null ? null : FormatExtension(san),
                CertificatePolicies = FormatExtension(FindExtension(certificate, "2.5.29.32")),
                AuthorityInformationAccess = FormatExtension(FindExtension(certificate, "1.3.6.1.5.5.7.1.1")),
                CrlDistributionPoints = FormatExtension(FindExtension(certificate, "2.5.29.31")),
                BasicConstraints = basicConstraints == null
                    ? null
                    : (basicConstraints.CertificateAuthority ? "CA" : "End entity") + (basicConstraints.HasPathLengthConstraint ? ", path length " + basicConstraints.PathLengthConstraint : string.Empty),
                HasPrivateKey = certificate.HasPrivateKey
            };
        }

        private static void PopulateSecurityDiagnostics(CertificateInspectionResult result, CertificateChainElementRole role)
        {
            if (result == null)
                return;

            result.Diagnostics.Clear();
            if (!string.IsNullOrWhiteSpace(result.Error))
                return;

            DateTime now = DateTime.Now;
            if (now < result.ValidFromDate)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Critical,
                    "certificateDiagnosticNotYetValid",
                    "Certificate is not valid until {0}.",
                    result.ValidFromDate.ToString("G", CultureInfo.CurrentCulture));
            }
            else if (now > result.ValidToDate)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Critical,
                    "certificateDiagnosticExpired",
                    "Certificate expired on {0}.",
                    result.ValidToDate.ToString("G", CultureInfo.CurrentCulture));
            }

            if (result.ChainTrustKnown && !result.ChainTrusted)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Warning,
                    "certificateDiagnosticUntrustedChain",
                    "Windows could not build a trusted certificate chain.");
            }

            if (result.RevocationStatus == CertificateRevocationStatus.Revoked)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Critical,
                    "certificateDiagnosticRevoked",
                    "The Windows chain engine reports that this certificate has been revoked.");
            }
            else if (result.RevocationStatus == CertificateRevocationStatus.Unavailable ||
                     result.RevocationStatus == CertificateRevocationStatus.Error)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Warning,
                    "certificateDiagnosticRevocationUnknown",
                    "Revocation status could not be established. This is not proof that the certificate is revoked.");
            }

            string signatureName = result.SignatureAlgorithm ?? string.Empty;
            string signatureOid = result.SignatureAlgorithmOid ?? string.Empty;
            if (signatureName.IndexOf("MD5", StringComparison.OrdinalIgnoreCase) >= 0 ||
                string.Equals(signatureOid, "1.2.840.113549.1.1.4", StringComparison.Ordinal))
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Critical,
                    "certificateDiagnosticWeakMd5Signature",
                    "The certificate uses an MD5 signature algorithm, which is cryptographically obsolete.");
            }
            else if (signatureName.IndexOf("SHA1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     string.Equals(signatureOid, "1.2.840.113549.1.1.5", StringComparison.Ordinal) ||
                     string.Equals(signatureOid, "1.2.840.10045.4.1", StringComparison.Ordinal) ||
                     string.Equals(signatureOid, "1.2.840.10040.4.3", StringComparison.Ordinal) ||
                     string.Equals(signatureOid, "1.3.14.3.2.29", StringComparison.Ordinal))
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Warning,
                    "certificateDiagnosticWeakSha1Signature",
                    "The certificate uses SHA-1, which is deprecated for digital signatures.");
            }

            bool isRsa = string.Equals(result.PublicKeyAlgorithmOid, "1.2.840.113549.1.1.1", StringComparison.Ordinal) ||
                         string.Equals(result.PublicKeyAlgorithmOid, "1.2.840.113549.1.1.10", StringComparison.Ordinal);
            bool isEc = string.Equals(result.PublicKeyAlgorithmOid, "1.2.840.10045.2.1", StringComparison.Ordinal);
            if (isRsa && result.PublicKeySize > 0 && result.PublicKeySize < 2048)
            {
                bool criticallyWeak = result.PublicKeySize < 1024;
                AddDiagnostic(result, criticallyWeak ? CertificateDiagnosticSeverity.Critical : CertificateDiagnosticSeverity.Warning,
                    criticallyWeak ? "certificateDiagnosticVeryWeakRsaKey" : "certificateDiagnosticWeakRsaKey",
                    criticallyWeak
                        ? "The RSA key is only {0} bits and is critically weak."
                        : "The RSA key is {0} bits; 2048 bits or more is recommended.",
                    result.PublicKeySize);
            }
            else if (isEc && result.PublicKeySize > 0 && result.PublicKeySize < 224)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Warning,
                    "certificateDiagnosticWeakEcKey",
                    "The elliptic-curve key is {0} bits; 224 bits or more is recommended.",
                    result.PublicKeySize);
            }

            if (result.IsCertificateAuthority && result.HasKeyUsageExtension && !result.KeyCertSignAllowed)
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Warning,
                    "certificateDiagnosticCaKeyUsage",
                    "The certificate is marked as a CA but its Key Usage extension does not permit certificate signing.");
            }

            if (role == CertificateChainElementRole.Leaf && !result.IsCertificateAuthority &&
                result.HasServerAuthenticationEku && string.IsNullOrWhiteSpace(result.SubjectAlternativeNames))
            {
                AddDiagnostic(result, CertificateDiagnosticSeverity.Warning,
                    "certificateDiagnosticServerMissingSan",
                    "The certificate allows TLS server authentication but does not contain a Subject Alternative Name extension.");
            }
        }

        private static void AddDiagnostic(
            CertificateInspectionResult result,
            CertificateDiagnosticSeverity severity,
            string resourceKey,
            string fallback,
            params object[] formatArguments)
        {
            string message = ToolText.Get(resourceKey, fallback);
            if (formatArguments != null && formatArguments.Length > 0)
                message = string.Format(CultureInfo.CurrentCulture, message, formatArguments);

            result.Diagnostics.Add(new CertificateDiagnostic
            {
                Severity = severity,
                Message = message
            });
        }

        private static void AddExtraCertificates(
            X509ChainPolicy policy,
            X509Certificate2 certificate,
            IList<X509Certificate2> relatedCertificates)
        {
            if (policy == null || relatedCertificates == null || relatedCertificates.Count == 0)
                return;

            foreach (X509Certificate2 related in relatedCertificates)
            {
                if (related == null || string.Equals(related.Thumbprint, certificate.Thumbprint, StringComparison.OrdinalIgnoreCase))
                    continue;
                policy.ExtraStore.Add(related);
            }
        }

        private static RevocationAssessment CheckRevocation(X509Certificate2 certificate, IList<X509Certificate2> relatedCertificates)
        {
            RevocationAssessment assessment = new RevocationAssessment();
            X509Chain chain = null;
            try
            {
                chain = new X509Chain();
                chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
                chain.ChainPolicy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
                chain.ChainPolicy.UrlRetrievalTimeout = TimeSpan.FromSeconds(4);
                AddExtraCertificates(chain.ChainPolicy, certificate, relatedCertificates);
                chain.Build(certificate);

                X509ChainStatus[] chainStatuses = chain.ChainStatus;
                int count = chain.ChainElements.Count;
                bool hasCheckedCertificate = false;
                bool hasUnavailable = HasAnyStatus(chainStatuses,
                    X509ChainStatusFlags.RevocationStatusUnknown |
                    X509ChainStatusFlags.OfflineRevocation |
                    X509ChainStatusFlags.PartialChain |
                    X509ChainStatusFlags.Cyclic);
                bool hasRevoked = HasAnyStatus(chainStatuses, X509ChainStatusFlags.Revoked);

                for (int i = 0; i < count; i++)
                {
                    X509ChainElement element = chain.ChainElements[i];
                    bool partialChain = HasAnyStatus(chainStatuses, X509ChainStatusFlags.PartialChain | X509ChainStatusFlags.Cyclic);
                    bool isRoot = i == count - 1 && (!partialChain || IsSelfIssued(element.Certificate));
                    RevocationElementAssessment elementAssessment = AssessRevocationElement(
                        element, chainStatuses, isRoot);
                    string thumbprint = element.Certificate.Thumbprint ?? string.Empty;
                    assessment.Elements[thumbprint] = elementAssessment;

                    if (elementAssessment.Status == CertificateRevocationStatus.Revoked)
                        hasRevoked = true;
                    else if (elementAssessment.Status == CertificateRevocationStatus.Unavailable)
                        hasUnavailable = true;
                    else if (elementAssessment.Status == CertificateRevocationStatus.Good)
                        hasCheckedCertificate = true;
                }

                if (count == 0 && !IsSelfIssued(certificate))
                    hasUnavailable = true;

                if (hasRevoked)
                    assessment.OverallStatus = CertificateRevocationStatus.Revoked;
                else if (hasUnavailable)
                    assessment.OverallStatus = CertificateRevocationStatus.Unavailable;
                else if (hasCheckedCertificate)
                    assessment.OverallStatus = CertificateRevocationStatus.Good;
                else
                    assessment.OverallStatus = CertificateRevocationStatus.NotChecked;

                switch (assessment.OverallStatus)
                {
                    case CertificateRevocationStatus.Good:
                        assessment.OverallDetail = ToolText.Get("certificateRevocationGoodDetail", "Windows completed online revocation checks without reporting a revoked certificate.");
                        break;
                    case CertificateRevocationStatus.Revoked:
                        assessment.OverallDetail = ToolText.Get("certificateRevocationRevokedDetail", "Windows reports that at least one certificate in this chain is revoked.");
                        break;
                    case CertificateRevocationStatus.Unavailable:
                        assessment.OverallDetail = ToolText.Get("certificateRevocationUnavailableDetail", "A revocation endpoint may be offline, unreachable, or unavailable for this chain.");
                        break;
                    default:
                        assessment.OverallDetail = ToolText.Get("certificateRevocationRootExcluded", "Root certificates are excluded from online revocation checks.");
                        break;
                }
            }
            catch (Exception ex)
            {
                assessment.OverallStatus = CertificateRevocationStatus.Error;
                assessment.OverallDetail = ToolText.Get("certificateRevocationErrorDetail", "Online revocation checking failed: ") + ex.Message;
            }
            finally
            {
                if (chain != null)
                    chain.Dispose();
            }

            return assessment;
        }

        private static RevocationElementAssessment AssessRevocationElement(
            X509ChainElement element,
            X509ChainStatus[] chainStatuses,
            bool isRoot)
        {
            RevocationElementAssessment assessment = new RevocationElementAssessment();
            if (isRoot)
            {
                assessment.Status = CertificateRevocationStatus.NotChecked;
                assessment.Detail = ToolText.Get("certificateRevocationRootExcluded", "Root certificates are excluded from online revocation checks.");
                return assessment;
            }

            X509ChainStatus[] elementStatuses = element == null ? null : element.ChainElementStatus;
            if (HasAnyStatus(elementStatuses, X509ChainStatusFlags.Revoked))
            {
                assessment.Status = CertificateRevocationStatus.Revoked;
                assessment.Detail = FormatChainStatus(elementStatuses, ToolText.Get("certificateRevocationRevoked", "Revoked"));
                return assessment;
            }

            if (HasAnyStatus(elementStatuses,
                    X509ChainStatusFlags.RevocationStatusUnknown |
                    X509ChainStatusFlags.OfflineRevocation |
                    X509ChainStatusFlags.PartialChain |
                    X509ChainStatusFlags.Cyclic) ||
                HasAnyStatus(chainStatuses,
                    X509ChainStatusFlags.RevocationStatusUnknown |
                    X509ChainStatusFlags.OfflineRevocation |
                    X509ChainStatusFlags.PartialChain |
                    X509ChainStatusFlags.Cyclic))
            {
                assessment.Status = CertificateRevocationStatus.Unavailable;
                assessment.Detail = ToolText.Get("certificateRevocationUnavailableDetail", "A revocation endpoint may be offline, unreachable, or unavailable for this chain.");
                return assessment;
            }

            assessment.Status = CertificateRevocationStatus.Good;
            assessment.Detail = ToolText.Get("certificateRevocationGoodDetail", "Windows completed online revocation checks without reporting a revoked certificate.");
            return assessment;
        }

        private static bool HasAnyStatus(IEnumerable<X509ChainStatus> statuses, X509ChainStatusFlags flags)
        {
            return statuses != null && statuses.Any(status => (status.Status & flags) != 0);
        }

        private static string FormatChainStatus(IEnumerable<X509ChainStatus> statuses, string fallback)
        {
            string[] names = (statuses ?? Enumerable.Empty<X509ChainStatus>())
                .Where(status => status.Status != X509ChainStatusFlags.NoError)
                .Select(status => status.Status.ToString())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return names.Length == 0 ? fallback : string.Join(", ", names);
        }

        private static bool IsSelfIssued(X509Certificate2 certificate)
        {
            return certificate != null && certificate.SubjectName.RawData.SequenceEqual(certificate.IssuerName.RawData);
        }

        private static X509Extension FindExtension(X509Certificate2 certificate, string oid)
        {
            return certificate == null ? null : certificate.Extensions.Cast<X509Extension>()
                .FirstOrDefault(extension => extension.Oid != null && string.Equals(extension.Oid.Value, oid, StringComparison.Ordinal));
        }

        private static string FormatExtension(X509Extension extension)
        {
            if (extension == null)
                return null;
            try
            {
                string formatted = extension.Format(false);
                return string.IsNullOrWhiteSpace(formatted)
                    ? ToolText.Get("certificateExtensionPresent", "Extension present but no formatted details are available.")
                    : formatted.Trim();
            }
            catch
            {
                return ToolText.Get("certificateExtensionPresent", "Extension present but no formatted details are available.");
            }
        }

        private static string ComputeSha256Fingerprint(byte[] encodedCertificate)
        {
            if (encodedCertificate == null || encodedCertificate.Length == 0)
                return null;

            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(encodedCertificate);
                return string.Join(":", hash.Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));
            }
        }

        private static CertificateChainElementRole GetChainElementRole(X509Certificate2 certificate, int index, int count, bool chainTrusted)
        {
            bool selfIssued = IsSelfIssued(certificate);
            if (index == 0 && count == 1 && selfIssued)
                return CertificateChainElementRole.LeafRoot;
            if (index == 0 && count == 1 && chainTrusted)
                return CertificateChainElementRole.Root;
            if (index == 0)
                return CertificateChainElementRole.Leaf;
            if (index == count - 1 && (selfIssued || chainTrusted))
                return CertificateChainElementRole.Root;
            return CertificateChainElementRole.Intermediate;
        }

        private static string GetChainElementStatus(X509ChainElement element)
        {
            X509ChainStatus[] elementStatuses = element == null ? null : element.ChainElementStatus;
            if (elementStatuses == null || elementStatuses.Length == 0)
                return ToolText.Get("certificateDetailsValid", "Valid");

            string[] statuses = elementStatuses
                .Where(status => status.Status != X509ChainStatusFlags.NoError)
                .Select(status => status.Status.ToString())
                .Where(status => !string.IsNullOrWhiteSpace(status))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return statuses.Length == 0
                ? ToolText.Get("certificateDetailsValid", "Valid")
                : string.Join(", ", statuses);
        }

        private static X509KeyUsageFlags GetKeyUsage(CertificatePurpose purpose)
        {
            if (purpose == CertificatePurpose.CodeSigning)
                return X509KeyUsageFlags.DigitalSignature;
            return X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment;
        }

        private static void AddEnhancedKeyUsage(CertificateRequest request, CertificatePurpose purpose)
        {
            OidCollection usages = new OidCollection();
            switch (purpose)
            {
                case CertificatePurpose.TlsServer:
                    usages.Add(new Oid(ServerAuthenticationOid));
                    break;
                case CertificatePurpose.TlsClient:
                    usages.Add(new Oid(ClientAuthenticationOid));
                    break;
                case CertificatePurpose.CodeSigning:
                    usages.Add(new Oid(CodeSigningOid));
                    break;
                case CertificatePurpose.TlsServerAndClient:
                    usages.Add(new Oid(ServerAuthenticationOid));
                    usages.Add(new Oid(ClientAuthenticationOid));
                    break;
                case CertificatePurpose.GeneralPurpose:
                    return;
            }

            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(usages, true));
        }

        private static void AddSubjectAlternativeNames(
            CertificateRequest request,
            IEnumerable<string> names,
            string commonName,
            CertificatePurpose purpose)
        {
            List<string> entries = (names ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if ((purpose == CertificatePurpose.TlsServer || purpose == CertificatePurpose.TlsServerAndClient) && entries.Count == 0)
                entries.Add(commonName.Trim());
            if (entries.Count == 0)
                return;

            SubjectAlternativeNameBuilder builder = new SubjectAlternativeNameBuilder();
            foreach (string entry in entries)
            {
                IPAddress address;
                if (IPAddress.TryParse(entry, out address))
                {
                    builder.AddIpAddress(address);
                    continue;
                }

                string dnsName = entry;
                bool wildcard = dnsName.StartsWith("*.", StringComparison.Ordinal);
                string normalized = wildcard ? dnsName.Substring(2) : dnsName;
                string ascii = new IdnMapping().GetAscii(normalized);
                builder.AddDnsName(wildcard ? "*." + ascii : ascii);
            }

            request.CertificateExtensions.Add(builder.Build(true));
        }

        private static string EscapeDistinguishedName(string value)
        {
            StringBuilder escaped = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (character == ',' || character == '+' || character == '"' || character == '\\' ||
                    character == '<' || character == '>' || character == ';' || character == '=')
                    escaped.Append('\\');
                if ((i == 0 && (character == '#' || character == ' ')) || (i == value.Length - 1 && character == ' '))
                    escaped.Append('\\');
                escaped.Append(character);
            }
            return escaped.ToString();
        }

        private static string WriteTemporary(string destination, byte[] bytes)
        {
            string directory = Path.GetDirectoryName(destination);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(temporary, bytes);
            return temporary;
        }

        private static void ReplaceFile(string temporary, string destination)
        {
            if (File.Exists(destination))
                File.Replace(temporary, destination, null);
            else
                File.Move(temporary, destination);
        }

        private static void TryDelete(string path)
        {
            try { if (!string.IsNullOrWhiteSpace(path) && File.Exists(path)) File.Delete(path); }
            catch { }
        }
    }
}
