using System;
using LinphoneXamarin.Entities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Linphone;
using System.Threading.Tasks;
using System.Diagnostics.Contracts;
using System.Text.RegularExpressions;
using LinphoneXamarin.Util;


namespace LinphoneXamarin.Services
{
    public sealed class ContactService
    {
        public Contact myContact { set; get; }
        public Contact VoicMail { set; get; }

        public List<Contact> allContacts = new List<Contact>();
        public FavListener favListener { set; get; }
        private static ContactService instance = null;
        private static readonly object padlock = new object();

        ContactService() { }

        public static ContactService Instance
        {
            get
            {
                lock (padlock)
                {
                    if (instance == null)
                    {
                        instance = new ContactService();
                    }
                    return instance;
                }
            }
        }

        public void getPhoneBookContacts()
        {
#if ANDROID || __IOS__
            
            addLog($"getPhoneBookContacts(), IsFirstLaunchForCurrentVersion: {VersionTracking.IsFirstLaunchForCurrentVersion}");
            if (VersionTracking.IsFirstLaunchForCurrentVersion)
            {
                allContacts = new List<Contact>();
            }
            Task.Run(() => DoGetPhoneBookContact());
#endif
        }


        public void resetMyContact()
        {
            var fs = MyFileSystem.Instance;
            var bc = fs.loadMyContact();
            if (bc != null)
                myContact = new Contact(bc);
            else
                myContact = new Contact("", "", "", "", new List<string>(), new List<MySendRequestHelper.ExtNumber>(), 0, ContactType.Aeonix, Presence.ONLINE);

            var cardentials = fs.loadLoginCardential(CardentialState.Aeonix);
            if (cardentials != null)
                myContact.userName = cardentials.userName;

            addLog("resetMyContact(), myContact username is: " + myContact.userName);
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "contacts_service");
            Console.WriteLine("omer:77 " + message);
#if WINDOWS_UWP
            System.Diagnostics.Debug.Write("omer:77 " + message);
#endif
        }


        public void clearServerUsers()
        {
            allContacts = new List<Contact>();
            getPhoneBookContacts();
        }

        public Contact updateContact(Contact contact, bool considerFav = false)
        {
            if (contact == null || contact.userName == null)
                return null;

            Contact result = allContacts.Find(c => c.userName.Equals(contact.userName));


            if (result != null)
            {
                if (contact.presenceStatus != Presence.NONE && contact.presenceStatus != Presence.BUSY)
                    result.presenceStatus = contact.presenceStatus;

                if (considerFav)
                {
                    result.isFav = contact.isFav;
                }
                result.allAliases = contact.allAliases;
                result.allExternalAliases = contact.allExternalAliases;
                result.firstName = contact.firstName;
                result.email = contact.email;
                result.primaryAlias = contact.primaryAlias;
                result.displayName = contact.displayName;
                result.description = contact.description;
                result.department = contact.department;
                result.company = contact.company;
                result.homeAddress = contact.homeAddress;
                result.phonebook = contact.phonebook;
                result.imageSignature = contact.imageSignature;
                result.type = contact.type;

            }
            else
            {
                result = contact;
                allContacts.Add(contact);
            }

            return result;
        }

        public void setMyVoiceMailGroup()
        {
            try
            {
                VoicMail = null;
                var vmId = MyFileSystem.Instance.loadVMID();
                addLog($"setMyVoiceMailGroup(), vm is {vmId}");
                if (vmId != null)
                {
                    VoicMail = allContacts.Find(i => i.type == ContactType.Group && i.displayName.Equals("VOICE_MAIL") && i.description != null && i.description.ToLower().Trim().Equals(vmId.ToLower().Trim()));
                    addLog($"setMyVoiceMailGroup(), vm is: {VoicMail}");
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        public void setContactRefId(string userName, string RefId)
        {
            Contact result = allContacts.Find(i => i.userName.Equals(userName));
            if (result != null)
            {
                result.monitorCrossRefID = RefId;
            }
        }


        public void updateContactPresenceByRefId(string RefId, Presence presence)
        {
            Contact contact = allContacts.Find(i => i.monitorCrossRefID.Equals(RefId));
            if (contact != null)
            {
                contact.presenceStatus = presence;
            }
        }

        public void updateContactPresenceByUserId(string userName, Presence presence)
        {

            if (userName.Equals(myContact.userName))
            {
                if (presence != Presence.BUSY)
                    myContact.presenceStatus = presence;
            }
            else
            {
                Contact result = allContacts.Find(i => i.userName.Equals(userName));
                if (result != null)
                {
                    result.presenceStatus = presence;
                }
            }
        }

        public Contact getContactByUserName(String userName)
        {
            Contact result = allContacts.Find(i => i.userName.Equals(userName));
            addLog($"getContactByUserName(),  contact user name: {userName}");
            if (result != null)
                addLog($"getContactByUserName(),  contact name is {result.displayName}");

            return result;
        }


        public Contact getContactByAlias(string alias)
        {
            if (alias != null && alias.StartsWith("9"))
                alias = alias.Substring(1, alias.Length - 1);
            addLog("getContactByAlias() " + alias);
            for (int i = 0; i < allContacts.Count; i++)
            {
                if (allContacts[i].allAliases != null)
                {
                    for (int t = 0; t < allContacts[i].allAliases.Count; t++)
                    {
                        if (allContacts[i].allAliases[t].Equals(alias))
                            return allContacts[i];
                    }
                }
                if (allContacts[i].allExternalAliases != null)
                {
                    for (int t = 0; t < allContacts[i].allExternalAliases.Count; t++)
                    {
                        if (allContacts[i].allExternalAliases[t] != null && allContacts[i].allExternalAliases[t].phoneNumber != null)
                        {
                            if (alias.Equals(allContacts[i].allExternalAliases[t].phoneNumber))
                                return allContacts[i];
                        }

                    }
                }
            }

            return null;
        }

        private string FetchDigitsOnlyFromPhoneNumber(string formattedNumber)
        {
            string actualNumber;
            actualNumber = formattedNumber;
            actualNumber = actualNumber.Replace("(", string.Empty);
            actualNumber = actualNumber.Replace(")", string.Empty);
            actualNumber = actualNumber.Replace("-", string.Empty);
            actualNumber = actualNumber.Replace(" ", string.Empty); //Blank
            actualNumber = actualNumber.Replace(".", string.Empty);
            //addLog("formattedNumber: " + formattedNumber + ", actualNumber: " + actualNumber);
            return actualNumber;
        }

        public Contact getGroupByAlias(string alias)
        {
            Contact result = allContacts.Find(i => i.type == ContactType.Group && i.primaryAlias.Equals(alias));
            return result;
        }

        public Task<List<Contact>> getGroupsAsync() => Task.Run(() => getAllGroups());

        private List<Contact> getAllGroups()
        {
            var result = allContacts.FindAll(i => i.type == ContactType.Group);
#if WINDOWS_UWP
            result.Add(new Contact("", "", "", "", new List<string>(), new List<MySendRequestHelper.ExtNumber>(), 0, ContactType.None, Presence.ONLINE));
#endif
            return result;
        }

        public bool toggleContactFavStatus(string userName, bool isGroup)
        {
            addLog("toggleContactFavStatus()");
            Contact relevantContact = allContacts.Find(i => i.userName.Equals(userName));
            if (relevantContact != null)
            {
                relevantContact.isFav = !relevantContact.isFav;
                if (relevantContact.isFav)
                {
                    AeonixInfoService.Instance.addFav(userName, isGroup, relevantContact.type == ContactType.Aeonix);
                }
                else
                {
                    AeonixInfoService.Instance.removeFav(userName, isGroup, relevantContact.type == ContactType.Aeonix);
                }
                fireFavListChanged();
                return relevantContact.isFav;
            }
            return false;
        }

        private void fireFavListChanged()
        {
            if (favListener != null)
            {
                favListener.onFavListChanged();
            }
        }

        public List<Contact> getContactByPartialName(string name)
        {
            List<Contact> contacts = allContacts.FindAll((c) =>
           {
               string s = $"{c.displayName},{c.userName},{c.firstName},";
               if (c.allAliases != null)
               {
                   foreach (var i in c.allAliases)
                   {
                       s += $"{i},";
                   }
               }
               if (c.allExternalAliases != null)
               {
                   foreach (var k in c.allExternalAliases)
                   {
                       s += $"{k.phoneNumber},";
                   }
               }
               //  string s = c.primaryAlias + c.displayName + c.userName;
               return c.type != ContactType.External && s.ToLower().IndexOf(name.ToLower()) > -1;
           }
            );

            if (contacts == null)
                contacts = new List<Contact>();

            return contacts;

        }

        public Task<List<Contact>> getAllFavAsync() => Task.Run(() => getAllFav());

        public List<Contact> getAllFav()
        {
            var result = allContacts.FindAll(i => i.isFav);
            return result;
        }

        public List<Contact> getAllAeonixContacts()
        {
            return allContacts.FindAll(i => i.type == ContactType.Aeonix);
        }

        public void loadContact()
        {
            var baseContacts = MyFileSystem.Instance.loadContacts();
            if (baseContacts != null)
            {
                List<Contact> contacts = new List<Contact>();
                foreach (var i in baseContacts)
                {
                    contacts.Add(new Contact(i));
                }
                allContacts = contacts;
            }
            addLog("contacts count from cache " + allContacts.Count);
        }
#if ANDROID || __IOS__
        private async Task DoGetPhoneBookContact()
        {
            try
            {
#if ANDROID
                var contacts = await CrossContactService.Current.GetContactListAsync();
#else
                var contacts = await Plugin.ContactService.CrossContactService.Current.GetContactListAsync();
#endif
                addLog($"DoGetPhoneBookContact(), contacts count is: {contacts.Count}");
                foreach (var contact in contacts)
                {
                    try
                    {
                        var extAliases = new List<MySendRequestHelper.ExtNumber>();
#if ANDROID
                        foreach (var num in contact.Numbers)
                        {
                            if (num != null)
                                extAliases.Add(new MySendRequestHelper.ExtNumber("EXTERNAL", num));
                            if (num != null)
                                extAliases.Add(new MySendRequestHelper.ExtNumber("EXTERNAL", FetchDigitsOnlyFromPhoneNumber(num)));
                        }
                        if (extAliases.Count > 0)
                        {
                            var c = new Contact($"{contact.Id}", contact.Name, "", extAliases[0].number, new List<string>(), extAliases, 0, ContactType.PhoneBook);
                            c.isFav = contact.isFavorite;
                            this.updateContact(c, true);
                        }
#elif __IOS__
                                char[] a = { '=', ',' };
                                 foreach(var num in contact.Numbers)
                                {
                                   var numbers = num.Split(a);
                                        if (numbers != null && numbers.Length > 0 && numbers[1] != null)
                                        {
                                            var trimNumber = FetchDigitsOnlyFromPhoneNumber(numbers[1]);
                                            extAliases.Add(new MySendRequestHelper.ExtNumber("EXTERNAL", trimNumber));
                                        }
                                    
                                }
                              if(extAliases.Count>0)
                               updateContact(new Contact(contact.Name + extAliases[0].number, contact.Name,"", extAliases[0].number, new List<string>(),extAliases, 0, ContactType.PhoneBook));
                            
#endif
                    }
                    catch (Exception err)
                    {
                        addLog(err.ToString());
                    }
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }
#endif
    }
}