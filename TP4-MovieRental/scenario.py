"""Déroule la partie III du TP4 sur l'application lancée (http://localhost:5004)."""
import html, http.cookiejar, os, re, time
import urllib.error, urllib.parse, urllib.request

BASE = "http://localhost:5004"
REGISTER, LOGIN = "/Identity/Account/Register", "/Identity/Account/Login"


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


class Browser:
    def __init__(self):
        cookies = urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar())
        self.opener = urllib.request.build_opener(NoRedirect, cookies)

    def send(self, url, data=None):
        body = urllib.parse.urlencode(data).encode() if data is not None else None
        try:
            response = self.opener.open(BASE + url, body)
        except urllib.error.HTTPError as error:
            response = error
        location = (response.headers.get("Location") or "").replace(BASE, "")
        self.html = html.unescape(response.read().decode())
        return f"{response.code} {location}".strip()

    def post(self, form, url, **data):
        self.send(form)
        token = re.search(r'__RequestVerificationToken" type="hidden" value="([^"]+)', self.html)[1]
        return self.send(url, {**data, "__RequestVerificationToken": token})

    def alert(self, url="/"):
        self.send(url)
        return " ".join(re.findall(r'class="alert[^>]*>([^<]+)', self.html))

    def rows(self, url):
        self.send(url)
        found = re.findall(r"<tr>(.*?)</tr>", self.html, re.S)
        return [re.sub(r"\s+", " ", re.sub("<[^>]+>", " ", row)).strip() for row in found[1:]]


anonymous, client, admin = Browser(), Browser(), Browser()
email, password = f"client{int(time.time())}@insat.tn", "Passw0rd1"

print("1. Catalogue anonyme :", anonymous.send("/"), "| lien « Mes locations » :", "Mes locations" in anonymous.html)
print("2. /Rental/MesLocations anonyme :", anonymous.send("/Rental/MesLocations"))
print("3. Inscription :", client.post(REGISTER, REGISTER, **{
    "Input.Email": email, "Input.City": "Tunis", "Input.Password": password, "Input.ConfirmPassword": password}))
client.send("/?onlyAvailable=true")
movies = re.findall(r"/Movie/Details/(\d+)", client.html)
if not movies:
    raise SystemExit("Aucun film disponible : ajoutez un film avec le compte admin puis relancez.")
movie = movies[0]
print("4. Location du film", movie, ":", client.post(f"/Movie/Details/{movie}", f"/Rental/Louer/{movie}"))
print("   Mes locations :", client.rows("/Rental/MesLocations"))
rental = re.search(r"/Rental/Details/(\d+)", client.html)[1]
client.alert()  # vide le message de succès
print("5. Deuxième location :", client.post("/", f"/Rental/Louer/{movie}"), "|", client.alert())
print("6. Client sur /Genre/Create :", client.send("/Genre/Create"))
print("   Connexion admin :", admin.post(LOGIN, LOGIN, **{
    "Input.Email": "admin@movierental.tn", "Input.Password": os.environ["Admin__Password"]}))
print("7. Création d'un genre :", admin.post("/Genre/Create", "/Genre/Create", Name="Horreur"), "|", admin.alert("/Genre"))
print("8. Utilisateurs :", admin.rows("/UserManagement"))
print("Q11. Location", rental, "vue par son client :", client.send(f"/Rental/Details/{rental}"),
      "| par un autre compte :", admin.send(f"/Rental/Details/{rental}"))
admin.send("/Stats/Sql")
print("\nSQL généré\n" + admin.html)
