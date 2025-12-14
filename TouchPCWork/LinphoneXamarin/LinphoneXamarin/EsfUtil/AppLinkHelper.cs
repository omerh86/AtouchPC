using LinphoneXamarin.Entities;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace LinphoneXamarin.EsfUtil
{
    public class AppLinkHelper
    {
        public void onLinkPressed(string linkParams)
        {
            var ls = LoginService.Instance;
            try
            {
                var dec = this.Decrypt(linkParams);
                addLog($"decryption {dec}");
                // var a = "{\"loginName\":\"2009\",\"password\":\"anx\",\"sipAdresses\":[{\"ip\":\"172.28.11.141\",\"port\":8080,\"transport\":2},{\"ip\":\"194.90.179.115\",\"port\":5081,\"transport\":2},{\"ip\":\"194.90.179.116\",\"port\":5081,\"transport\":2}],\"expTime\":1684149047612172800}";
                var loginInfo = JsonConvert.DeserializeObject<LoginInfo>(dec);
                if (isValid(loginInfo))
                    ls.saveTr87Cardential(loginInfo);
                else
                {
                    ls.saveTr87Cardential(null);
                    addLog($"link is not valid!");
                }

                ls.autoRegister = true;
                ls.loginRegistrationListener?.onAutoLoginRequest();


            }
            catch (Exception err)
            {
                addLog(err.ToString());
                ls.saveTr87Cardential(null);
                ls.loginRegistrationListener?.onAutoLoginRequest();
            }
        }

        public bool isValid(LoginInfo loginInfo)
        {
            if (loginInfo != null &&
                      loginInfo.sipAdresses != null &&
                      !String.IsNullOrEmpty(loginInfo.sipAdresses[0].ip) &&
                      !String.IsNullOrEmpty(loginInfo.password) &&
                      !String.IsNullOrEmpty(loginInfo.loginName) &&
                      !isExpired(loginInfo.expTime))
                return true;

            return false;
        }

        public LoginInfo onScan(string scanText)
        {
            try
            {
                var s = scanText.Split("atouch-auto-register/");
                var dec = this.Decrypt(s[1]);
                addLog($"decryption {dec}");
                //  var a = "{\"loginName\":\"2009\",\"password\":\"anx\",\"sipAdresses\":[{\"ip\":\"172.28.11.141\",\"port\":8080,\"transport\":2},{\"ip\":\"194.90.179.115\",\"port\":5081,\"transport\":2},{\"ip\":\"194.90.179.116\",\"port\":5081,\"transport\":2}],\"expTime\":1684149047612172800}";
                return JsonConvert.DeserializeObject<LoginInfo>(dec);

            }
            catch (Exception err)
            {
                return null;
            }
        }

        private bool isExpired(long t)
        {
            var dueDate = TimeHelper.Instance.FromUnixTime(t);
            var now = DateTime.Now.ToLocalTime();
            addLog($" now is {now.ToString()}, dueDate is {dueDate.ToString()}");
            return now > dueDate;
            //return true;
        }

        private string Decrypt(string TextToDecrypt)
        {
            var privateKey = "MIICWwIBAAKBgGxVwT3aCVKERYBR02deo492aI8EBXyWcKYA25ehoZqG5BsYzZmg" +
"j02Ru+SiBuaLnwQuikgbbKgrHje/tM1F2B8nE7faIO8/4Jd6a9v+1YhDUnQnaCvH" +
"gIB3+cHlsKX86779u2CxfrhiI7+wCyMRhUUIrWwusxVPqd/wNiLOrGITAgMBAAEC" +
"gYBHpi+4CIxB1tlglL2MkDr8lwNwEujODXFTWR3imzOWT8Bta2oPQPGGC+yIueB2" +
"ecEhsuYh6oFid6H0nQWm/ZqBoc2Y3BUyHCrDaayppnTnLLnV4822umsD8QktDFsE" +
"zED2pso9ngm6wyQLp9EmZW/IOTiQmiOdlgk2UfiSjtCIgQJBAL4kNzXe+SFlm13G" +
"ug0BwNdZvucG70pt/uJuN+C3nIiZ6hXP5K2C9Q418nIvBF++USm2dFZEuY0Vyxij" +
"nfyUKI0CQQCR28iX48F5gJAS34TTJ+DtVfbA+QkIWs7oiG6U8WAACexqfY4cUi2o" +
"m5gQC9pVCU4o2+IYMYynarZGte30kZ0fAkEAj4hHJSNsbQmGfwPE7oykRew5b6yM" +
"dmMSRVtuUvRH9dY6Hr0Qoup4koGmwws7AgtouVRB/d1jNF1/MtpQKJqvAQJAXvUB" +
"ELF8AcgLA6XKlTqlgp3WeScoFEJaNdSseVbzMtNDEMkQvatagkxZoQi2aWoXck5E" +
"UY/gjBXS+RH0CqbJ7QJAHYpX3OlxxTqyCNIVv2KQQAmK8oPGeL663jcxWQJxp1ZA" +
"qsJ9dKnqF8QyRJw5o6Nl5O81S5wh4dBJfvRFP4URNQHGAsdubWuR7Eu7EYbU4VkF";
            byte[] Results;
            byte[] plainTextBytes = StringToByteArray(TextToDecrypt);
            // byte[] plainTextBytes = System.Text.Encoding.UTF8.GetBytes(TextToDecrypt);
            TextToDecrypt = System.Convert.ToBase64String(plainTextBytes);

            //byte[] TextToDecryptArray = Convert.FromBase64String(TextToDecrypt);
            byte[] TDESKey = Encoding.UTF8.GetBytes(privateKey);
            System.Array.Resize(ref TDESKey, 192 / 8);

            TripleDESCryptoServiceProvider TDESAlgorithm = new TripleDESCryptoServiceProvider();
            TDESAlgorithm.Key = TDESKey;
            TDESAlgorithm.Mode = CipherMode.ECB;
            // TDESAlgorithm.Padding = PaddingMode.Zeros;



            try
            {
                ICryptoTransform Decryptor = TDESAlgorithm.CreateDecryptor();
                Results = Decryptor.TransformFinalBlock(plainTextBytes, 0, plainTextBytes.Length);
            }
            finally
            {
                TDESAlgorithm.Clear();
            }
            return Encoding.UTF8.GetString(Results);
        }

        private byte[] StringToByteArray(string hex)
        {
            return Enumerable.Range(0, hex.Length)
                             .Where(x => x % 2 == 0)
                             .Select(x => Convert.ToByte(hex.Substring(x, 2), 16))
                             .ToArray();
        }


        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "AppLinkHelper");
            Console.WriteLine($"omer333: {message}");
        }
    }
}
